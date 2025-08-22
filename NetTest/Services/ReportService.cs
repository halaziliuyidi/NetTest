using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NetTest.Models;

namespace NetTest.Services
{
    public interface IReportService
    {
        Task<string> ExportReportAsync(List<TestResult> results, string title = "通信测试报告");
        Task<TestReport> ImportReportAsync(string filePath);
        Task<string> SaveReportAsJsonAsync(List<TestResult> results, string filePath, string title = "通信测试报告");
        Task<TestReport> LoadReportFromJsonAsync(string filePath);
    }

    public class ReportService : IReportService
    {
        public async Task<string> ExportReportAsync(List<TestResult> results, string title = "通信测试报告")
        {
            var report = new TestReport
            {
                Title = title,
                GeneratedTime = DateTime.Now,
                Results = results
            };

            report.CalculateStatistics();

            var fileName = $"TestReport_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

            var reportContent = report.GenerateTextReport();
            await File.WriteAllTextAsync(filePath, reportContent, System.Text.Encoding.UTF8);

            return filePath;
        }

        public async Task<TestReport> ImportReportAsync(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("报告文件不存在");

            var extension = Path.GetExtension(filePath).ToLower();
            
            return extension switch
            {
                ".json" => await LoadReportFromJsonAsync(filePath),
                ".txt" => await ParseTextReportAsync(filePath),
                _ => throw new NotSupportedException("不支持的文件格式，请选择 .txt 或 .json 文件")
            };
        }

        public async Task<string> SaveReportAsJsonAsync(List<TestResult> results, string filePath, string title = "通信测试报告")
        {
            var report = new TestReport
            {
                Title = title,
                GeneratedTime = DateTime.Now,
                Results = results
            };

            report.CalculateStatistics();

            var json = JsonConvert.SerializeObject(report, Formatting.Indented);
            await File.WriteAllTextAsync(filePath, json, System.Text.Encoding.UTF8);

            return filePath;
        }

        public async Task<TestReport> LoadReportFromJsonAsync(string filePath)
        {
            var json = await File.ReadAllTextAsync(filePath, System.Text.Encoding.UTF8);
            var report = JsonConvert.DeserializeObject<TestReport>(json);
            
            if (report == null)
                throw new InvalidDataException("无法解析报告文件");

            return report;
        }

        private async Task<TestReport> ParseTextReportAsync(string filePath)
        {
            var content = await File.ReadAllTextAsync(filePath, System.Text.Encoding.UTF8);
            var report = new TestReport();

            try
            {
                // 简单的文本解析逻辑
                var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var line in lines)
                {
                    var trimmedLine = line.Trim();
                    
                    if (trimmedLine.StartsWith("报告标题:"))
                    {
                        report.Title = trimmedLine.Substring("报告标题:".Length).Trim();
                    }
                    else if (trimmedLine.StartsWith("生成时间:"))
                    {
                        var timeStr = trimmedLine.Substring("生成时间:".Length).Trim();
                        if (DateTime.TryParse(timeStr, out var dateTime))
                        {
                            report.GeneratedTime = dateTime;
                        }
                    }
                    else if (trimmedLine.StartsWith("测试版本:"))
                    {
                        report.Version = trimmedLine.Substring("测试版本:".Length).Trim();
                    }
                }

                // 由于文本格式的限制，这里只能解析基本信息
                // 实际项目中建议使用 JSON 格式保存详细数据
                report.Results = new List<TestResult>();
                report.CalculateStatistics();
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"解析文本报告失败: {ex.Message}");
            }

            return report;
        }
    }
}
