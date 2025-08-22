using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetTest.Models;
using NetTest.Services;
using Avalonia.Platform.Storage;

namespace NetTest.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly ICommunicationService _communicationService;
        private readonly IReportService _reportService;
        private readonly IFileDialogService _fileDialogService;

        public MainViewModel()
        {
            try
            {
                _communicationService = new CommunicationService();
                _reportService = new ReportService();
                _fileDialogService = new FileDialogService();
                
                // 先初始化命令，避免Configuration属性变化时的空引用
                InitializeCommands();
                
                // 然后初始化配置和结果集合
                Configuration = new TestConfiguration();
                TestResults = new ObservableCollection<TestResult>();
                
                // 订阅Configuration的属性变化事件
                Configuration.PropertyChanged += OnConfigurationPropertyChanged;
                
                // 订阅TestResults集合变化事件
                TestResults.CollectionChanged += OnTestResultsCollectionChanged;
                
                RefreshComPorts();
            }
            catch (Exception ex)
            {
                // 如果构造函数失败，创建一个最小配置
                _communicationService = new CommunicationService();
                _reportService = new ReportService();
                _fileDialogService = new FileDialogService();
                
                // 确保命令先初始化
                InitializeCommands();
                
                Configuration = new TestConfiguration();
                TestResults = new ObservableCollection<TestResult>();
                
                // 订阅Configuration的属性变化事件
                Configuration.PropertyChanged += OnConfigurationPropertyChanged;
                
                // 订阅TestResults集合变化事件
                TestResults.CollectionChanged += OnTestResultsCollectionChanged;
                
                StatusMessage = $"初始化错误: {ex.Message}";
            }
        }

        [ObservableProperty]
        private TestConfiguration configuration;

        [ObservableProperty]
        private ObservableCollection<TestResult> testResults;

        [ObservableProperty]
        private TestResult? selectedTestResult;

        [ObservableProperty]
        private bool isTesting;

        [ObservableProperty]
        private string statusMessage = "就绪";

        [ObservableProperty]
        private int currentProgress = 0;

        [ObservableProperty]
        private int totalProgress = 0;

        [ObservableProperty]
        private bool isProgressVisible = false;

        private CancellationTokenSource? _cancellationTokenSource;

        public ICommand SendMessageCommand { get; private set; } = null!;
        public ICommand StopSendingCommand { get; private set; } = null!;
        public ICommand ClearResultsCommand { get; private set; } = null!;
        public ICommand ExportReportCommand { get; private set; } = null!;
        public ICommand ExportAllReportsCommand { get; private set; } = null!;
        public ICommand ImportReportCommand { get; private set; } = null!;
        public ICommand RefreshComPortsCommand { get; private set; } = null!;
        public ICommand ShowDetailCommand { get; private set; } = null!;

        private void InitializeCommands()
        {
            SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, CanSendMessage);
            StopSendingCommand = new RelayCommand(StopSending, CanStopSending);
            ClearResultsCommand = new RelayCommand(ClearResults);
            ExportReportCommand = new AsyncRelayCommand(ExportReportAsync, CanExportReport);
            ExportAllReportsCommand = new AsyncRelayCommand(ExportAllReportsAsync);
            ImportReportCommand = new AsyncRelayCommand(ImportReportAsync);
            RefreshComPortsCommand = new RelayCommand(RefreshComPorts);
            ShowDetailCommand = new RelayCommand<TestResult>(ShowDetail);
        }

        private bool CanSendMessage()
        {
            if (IsTesting) return false;
            
            if (Configuration == null || string.IsNullOrWhiteSpace(Configuration.Message))
                return false;

            switch (Configuration.SelectedProtocol)
            {
                case ProtocolType.UDP:
                case ProtocolType.TCP:
                    return !string.IsNullOrWhiteSpace(Configuration.TargetIp) && 
                           Configuration.Port > 0 && Configuration.Port <= 65535;
                
                case ProtocolType.Serial:
                    return !string.IsNullOrWhiteSpace(Configuration.SelectedComPort);
                
                default:
                    return false;
            }
        }

        private bool CanExportReport()
        {
            return SelectedTestResult != null;
        }

        private bool CanExportAllReports()
        {
            return TestResults != null && TestResults.Any();
        }

        private async Task SendMessageAsync()
        {
            try
            {
                _cancellationTokenSource = new CancellationTokenSource();
                
                // 初始化进度
                CurrentProgress = 0;
                TotalProgress = Configuration.SendCount;
                IsProgressVisible = true;
                
                IsTesting = true;
                
                // 确保停止命令状态得到更新
                ((RelayCommand)StopSendingCommand).NotifyCanExecuteChanged();
                
                StatusMessage = $"正在发送消息... (0/{TotalProgress})";

                // 创建进度回调
                var progress = new Progress<int>(current =>
                {
                    CurrentProgress = current;
                    // 只有在测试进行中才更新进度状态消息
                    if (IsTesting && _cancellationTokenSource != null && !_cancellationTokenSource.Token.IsCancellationRequested)
                    {
                        StatusMessage = $"正在发送消息... ({current}/{TotalProgress})";
                    }
                });

                var result = await _communicationService.SendMessageAsync(Configuration, _cancellationTokenSource.Token, progress);
                
                TestResults.Insert(0, result);
                // 短暂延迟确保所有异步进度回调完成
                await Task.Delay(100);
                StatusMessage = "发送完毕";
            }
            catch (OperationCanceledException)
            {
                var cancelResult = new TestResult
                {
                    Protocol = Configuration.SelectedProtocol,
                    Status = TestStatus.Failed,
                    Message = Configuration.Message,
                    DetailedInfo = "发送操作已被用户取消",
                    Target = GetTargetInfo(),
                    Format = Configuration.MessageFormat,
                    SendCount = Configuration.SendCount,
                    SendInterval = Configuration.SendInterval
                };
                
                TestResults.Insert(0, cancelResult);
                StatusMessage = "发送已停止";
            }
            catch (Exception ex)
            {
                var errorResult = new TestResult
                {
                    Protocol = Configuration.SelectedProtocol,
                    Status = TestStatus.Failed,
                    Message = Configuration.Message,
                    DetailedInfo = $"发送异常: {ex.Message}",
                    Target = GetTargetInfo(),
                    Format = Configuration.MessageFormat,
                    SendCount = Configuration.SendCount,
                    SendInterval = Configuration.SendInterval
                };
                
                TestResults.Insert(0, errorResult);
                StatusMessage = "发送失败";
            }
            finally
            {
                // 确保进度相关状态先重置
                IsProgressVisible = false;
                CurrentProgress = 0;
                TotalProgress = 0;
                
                // 短暂延迟确保状态消息稳定
                await Task.Delay(50);
                
                // 最后设置测试状态为完成
                IsTesting = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        private void ClearResults()
        {
            TestResults.Clear();
            StatusMessage = "已清空测试结果";
        }

        private void StopSending()
        {
            if (_cancellationTokenSource != null && !_cancellationTokenSource.Token.IsCancellationRequested)
            {
                _cancellationTokenSource.Cancel();
                StatusMessage = "正在停止发送...";
            }
        }

        private bool CanStopSending()
        {
            return IsTesting && _cancellationTokenSource != null && !_cancellationTokenSource.Token.IsCancellationRequested;
        }

        private async Task<string?> SelectExportFilePathAsync(string reportType)
        {
            var defaultFileName = $"NetTest_{reportType}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            return await _fileDialogService.ShowSaveFileDialogAsync(defaultFileName, $"导出{reportType}");
        }

        private async Task ExportReportAsync()
        {
            try
            {
                if (SelectedTestResult == null)
                {
                    StatusMessage = "请先选择要导出的测试记录";
                    return;
                }

                StatusMessage = "正在导出选中的测试记录...";
                
                // 让用户选择保存位置
                var filePath = await SelectExportFilePathAsync("选中测试记录");
                if (string.IsNullOrEmpty(filePath))
                {
                    StatusMessage = "已取消导出";
                    return;
                }
                
                // 创建只包含选中记录的报告
                var singleRecordList = new List<TestResult> { SelectedTestResult };
                var savedPath = await _reportService.SaveReportAsJsonAsync(singleRecordList, filePath, "选中测试记录");
                StatusMessage = $"测试记录已导出到: {savedPath}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"导出失败: {ex.Message}";
            }
        }

        private async Task ExportAllReportsAsync()
        {
            try
            {
                if (TestResults == null || !TestResults.Any())
                {
                    StatusMessage = "没有测试记录可导出";
                    return;
                }

                StatusMessage = "正在导出所有测试记录...";
                
                // 让用户选择保存位置
                var filePath = await SelectExportFilePathAsync("所有测试记录");
                if (string.IsNullOrEmpty(filePath))
                {
                    StatusMessage = "已取消导出";
                    return;
                }
                
                var savedPath = await _reportService.SaveReportAsJsonAsync(TestResults.ToList(), filePath, "完整测试报告");
                StatusMessage = $"所有测试记录已导出到: {savedPath}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"导出失败: {ex.Message}";
            }
        }

        private async Task ImportReportAsync()
        {
            try
            {
                StatusMessage = "正在选择报告文件...";
                
                var filePath = await _fileDialogService.ShowOpenFileDialogAsync("选择要导入的测试报告");
                if (string.IsNullOrEmpty(filePath))
                {
                    StatusMessage = "已取消导入";
                    return;
                }
                
                StatusMessage = "正在导入报告...";
                
                if (!File.Exists(filePath))
                {
                    StatusMessage = "文件不存在";
                    return;
                }

                var report = await _reportService.ImportReportAsync(filePath);
                
                TestResults.Clear();
                foreach (var result in report.Results.OrderByDescending(r => r.Timestamp))
                {
                    TestResults.Add(result);
                }
                
                StatusMessage = $"已导入 {report.Results.Count} 条测试记录";
            }
            catch (Exception ex)
            {
                StatusMessage = $"导入失败: {ex.Message}";
            }
        }

        private void RefreshComPorts()
        {
            try
            {
                var ports = SerialPort.GetPortNames();
                Configuration.AvailableComPorts.Clear();
                
                foreach (var port in ports)
                {
                    Configuration.AvailableComPorts.Add(port);
                }

                if (Configuration.AvailableComPorts.Any() && 
                    !Configuration.AvailableComPorts.Contains(Configuration.SelectedComPort))
                {
                    Configuration.SelectedComPort = Configuration.AvailableComPorts.First();
                }

                StatusMessage = $"已刷新串口列表，找到 {ports.Length} 个串口";
            }
            catch (Exception ex)
            {
                StatusMessage = $"刷新串口列表失败: {ex.Message}";
            }
        }

        private void ShowDetail(TestResult? result)
        {
            if (result != null)
            {
                SelectedTestResult = result;
                // 这里可以弹出详细信息对话框
                StatusMessage = $"查看 {result.Timestamp:HH:mm:ss} 的测试详情";
            }
        }

        private string GetTargetInfo()
        {
            return Configuration.SelectedProtocol switch
            {
                ProtocolType.UDP => $"UDP {Configuration.TargetIp}:{Configuration.Port}",
                ProtocolType.TCP => $"TCP {Configuration.TargetIp}:{Configuration.Port}",
                ProtocolType.Serial => $"串口 {Configuration.SelectedComPort}",
                _ => "未知"
            };
        }

        partial void OnConfigurationChanged(TestConfiguration value)
        {
            // 当配置改变时，重新评估命令状态
            // 确保命令已经初始化后再调用
            if (SendMessageCommand != null)
            {
                ((AsyncRelayCommand)SendMessageCommand).NotifyCanExecuteChanged();
            }
        }

        partial void OnSelectedTestResultChanged(TestResult? value)
        {
            // 当选中的测试结果改变时，更新导出命令状态
            if (ExportReportCommand != null)
            {
                ((AsyncRelayCommand)ExportReportCommand).NotifyCanExecuteChanged();
            }
        }

        partial void OnTestResultsChanged(ObservableCollection<TestResult> value)
        {
            // 当TestResults集合改变时，更新导出命令状态
            if (ExportReportCommand != null)
            {
                ((AsyncRelayCommand)ExportReportCommand).NotifyCanExecuteChanged();
            }
            if (ExportAllReportsCommand != null)
            {
                ((AsyncRelayCommand)ExportAllReportsCommand).NotifyCanExecuteChanged();
            }
        }

        partial void OnIsTestingChanged(bool value)
        {
            // 当测试状态改变时，更新命令状态
            if (SendMessageCommand != null)
            {
                ((AsyncRelayCommand)SendMessageCommand).NotifyCanExecuteChanged();
            }
            if (StopSendingCommand != null)
            {
                ((RelayCommand)StopSendingCommand).NotifyCanExecuteChanged();
            }
        }

        private void OnConfigurationPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            // Configuration的任何属性变化都重新评估命令状态
            if (SendMessageCommand != null)
            {
                ((AsyncRelayCommand)SendMessageCommand).NotifyCanExecuteChanged();
            }
        }

        private void OnTestResultsCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            // TestResults集合内容变化时，更新导出命令状态
            if (ExportReportCommand != null)
            {
                ((AsyncRelayCommand)ExportReportCommand).NotifyCanExecuteChanged();
            }
            if (ExportAllReportsCommand != null)
            {
                ((AsyncRelayCommand)ExportAllReportsCommand).NotifyCanExecuteChanged();
            }
        }
    }
}
