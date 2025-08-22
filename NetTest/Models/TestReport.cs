using System;
using System.Collections.Generic;
using System.Linq;

namespace NetTest.Models
{
    public class TestReport
    {
        public string Title { get; set; } = string.Empty;
        public DateTime GeneratedTime { get; set; }
        public string Version { get; set; } = "1.0";
        public List<TestResult> Results { get; set; } = new();
        public TestStatistics Statistics { get; set; } = new();

        public void CalculateStatistics()
        {
            Statistics.TotalTests = Results.Count;
            Statistics.SuccessfulTests = Results.Count(r => r.Status == TestStatus.Success);
            Statistics.FailedTests = Results.Count(r => r.Status == TestStatus.Failed);
            Statistics.SuccessRate = Statistics.TotalTests > 0 
                ? (double)Statistics.SuccessfulTests / Statistics.TotalTests * 100 
                : 0;

            if (Results.Any())
            {
                Statistics.StartTime = Results.Min(r => r.Timestamp);
                Statistics.EndTime = Results.Max(r => r.Timestamp);
                Statistics.Duration = Statistics.EndTime - Statistics.StartTime;
            }

            Statistics.ProtocolDistribution = Results
                .GroupBy(r => r.Protocol)
                .ToDictionary(g => g.Key.ToString(), g => g.Count());
        }

        public string GenerateTextReport()
        {
            var report = $@"
=====================================
         网络通信测试报告
=====================================

报告标题: {Title}
生成时间: {GeneratedTime:yyyy-MM-dd HH:mm:ss}
测试版本: {Version}

=====================================
         测试统计信息
=====================================

总测试数: {Statistics.TotalTests}
成功测试: {Statistics.SuccessfulTests}
失败测试: {Statistics.FailedTests}
成功率: {Statistics.SuccessRate:F2}%
测试开始时间: {Statistics.StartTime:yyyy-MM-dd HH:mm:ss}
测试结束时间: {Statistics.EndTime:yyyy-MM-dd HH:mm:ss}
总耗时: {Statistics.Duration}

协议分布:
{string.Join("\n", Statistics.ProtocolDistribution.Select(kvp => $"  {kvp.Key}: {kvp.Value} 次"))}

=====================================
         详细测试结果
=====================================

";

            foreach (var result in Results.OrderBy(r => r.Timestamp))
            {
                report += $@"
时间: {result.Timestamp:yyyy-MM-dd HH:mm:ss}
协议: {result.Protocol}
目标: {result.Target}
状态: {result.StatusText}
消息格式: {result.Format}
发送次数: {result.SendCount}
发送间隔: {result.SendInterval}ms
消息内容: {result.Message}
详细信息: {result.DetailedInfo}
-------------------------------------
";
            }

            return report;
        }
    }

    public class TestStatistics
    {
        public int TotalTests { get; set; }
        public int SuccessfulTests { get; set; }
        public int FailedTests { get; set; }
        public double SuccessRate { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration { get; set; }
        public Dictionary<string, int> ProtocolDistribution { get; set; } = new();
    }
}
