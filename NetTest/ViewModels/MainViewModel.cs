using System;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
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

        public MainViewModel()
        {
            try
            {
                _communicationService = new CommunicationService();
                _reportService = new ReportService();
                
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

        public ICommand SendMessageCommand { get; private set; } = null!;
        public ICommand ClearResultsCommand { get; private set; } = null!;
        public ICommand ExportReportCommand { get; private set; } = null!;
        public ICommand ImportReportCommand { get; private set; } = null!;
        public ICommand RefreshComPortsCommand { get; private set; } = null!;
        public ICommand ShowDetailCommand { get; private set; } = null!;

        private void InitializeCommands()
        {
            SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, CanSendMessage);
            ClearResultsCommand = new RelayCommand(ClearResults);
            ExportReportCommand = new AsyncRelayCommand(ExportReportAsync, CanExportReport);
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
            return TestResults != null && TestResults.Any();
        }

        private async Task SendMessageAsync()
        {
            try
            {
                IsTesting = true;
                StatusMessage = "正在发送消息...";

                var result = await _communicationService.SendMessageAsync(Configuration);
                
                TestResults.Insert(0, result);
                StatusMessage = result.Status == TestStatus.Success ? "发送成功" : "发送失败";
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
                IsTesting = false;
            }
        }

        private void ClearResults()
        {
            TestResults.Clear();
            StatusMessage = "已清空测试结果";
        }

        private async Task ExportReportAsync()
        {
            try
            {
                StatusMessage = "正在导出报告...";
                
                var filePath = await _reportService.ExportReportAsync(TestResults.ToList());
                StatusMessage = $"报告已导出到: {filePath}";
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
                StatusMessage = "正在导入报告...";
                
                // 这里需要文件选择对话框，暂时使用固定路径作为示例
                var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var testFile = System.IO.Path.Combine(desktopPath, "test_report.json");
                
                if (System.IO.File.Exists(testFile))
                {
                    var report = await _reportService.ImportReportAsync(testFile);
                    
                    TestResults.Clear();
                    foreach (var result in report.Results.OrderByDescending(r => r.Timestamp))
                    {
                        TestResults.Add(result);
                    }
                    
                    StatusMessage = $"已导入 {report.Results.Count} 条测试记录";
                }
                else
                {
                    StatusMessage = "未找到测试报告文件";
                }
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

        partial void OnTestResultsChanged(ObservableCollection<TestResult> value)
        {
            // 当TestResults集合改变时，更新导出命令状态
            if (ExportReportCommand != null)
            {
                ((AsyncRelayCommand)ExportReportCommand).NotifyCanExecuteChanged();
            }
        }

        partial void OnIsTestingChanged(bool value)
        {
            // 当测试状态改变时，更新命令状态
            if (SendMessageCommand != null)
            {
                ((AsyncRelayCommand)SendMessageCommand).NotifyCanExecuteChanged();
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
        }
    }
}
