using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NetTest.Models;
using NetTest.Services;

namespace NetTest.ConsoleTest
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("网络通信测试工具 - 控制台版本");
            Console.WriteLine("=====================================");

            var communicationService = new CommunicationService();
            var reportService = new ReportService();

            // 测试 UDP 通信
            Console.WriteLine("\n1. 测试 UDP 通信");
            Console.WriteLine("-------------------");

            var udpConfig = new TestConfiguration
            {
                SelectedProtocol = ProtocolType.UDP,
                TargetIp = "127.0.0.1",
                Port = 8080,
                Message = "Hello UDP Server!",
                MessageFormat = MessageFormat.ASCII,
                SendCount = 3,
                SendInterval = 1000
            };

            try
            {
                var udpResult = await communicationService.SendMessageAsync(udpConfig);
                Console.WriteLine($"UDP 测试结果: {udpResult.StatusText}");
                Console.WriteLine($"详细信息: {udpResult.DetailedInfo}");
                Console.WriteLine($"目标: {udpResult.Target}");
                Console.WriteLine($"时间: {udpResult.Timestamp:yyyy-MM-dd HH:mm:ss}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UDP 测试失败: {ex.Message}");
            }

            // 测试 TCP 通信
            Console.WriteLine("\n2. 测试 TCP 通信");
            Console.WriteLine("-------------------");

            var tcpConfig = new TestConfiguration
            {
                SelectedProtocol = ProtocolType.TCP,
                TargetIp = "www.baidu.com",
                Port = 80,
                Message = "GET / HTTP/1.1\r\nHost: www.baidu.com\r\n\r\n",
                MessageFormat = MessageFormat.ASCII,
                SendCount = 1,
                SendInterval = 0
            };

            try
            {
                var tcpResult = await communicationService.SendMessageAsync(tcpConfig);
                Console.WriteLine($"TCP 测试结果: {tcpResult.StatusText}");
                Console.WriteLine($"详细信息: {tcpResult.DetailedInfo}");
                Console.WriteLine($"目标: {tcpResult.Target}");
                Console.WriteLine($"时间: {tcpResult.Timestamp:yyyy-MM-dd HH:mm:ss}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"TCP 测试失败: {ex.Message}");
            }

            // 测试 HEX 格式
            Console.WriteLine("\n3. 测试 HEX 格式消息");
            Console.WriteLine("-------------------");

            var hexConfig = new TestConfiguration
            {
                SelectedProtocol = ProtocolType.UDP,
                TargetIp = "127.0.0.1",
                Port = 8080,
                Message = "48656C6C6F20484558", // "Hello HEX" in hex
                MessageFormat = MessageFormat.HEX,
                SendCount = 1,
                SendInterval = 0
            };

            try
            {
                var hexResult = await communicationService.SendMessageAsync(hexConfig);
                Console.WriteLine($"HEX 测试结果: {hexResult.StatusText}");
                Console.WriteLine($"详细信息: {hexResult.DetailedInfo}");
                Console.WriteLine($"消息内容: {hexResult.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"HEX 测试失败: {ex.Message}");
            }

            // 测试报告功能
            Console.WriteLine("\n4. 测试报告功能");
            Console.WriteLine("-------------------");

            try
            {
                var testResults = new List<TestResult>
                {
                    new TestResult
                    {
                        Protocol = ProtocolType.UDP,
                        Status = TestStatus.Success,
                        Message = "Test message 1",
                        Target = "UDP 127.0.0.1:8080",
                        Format = MessageFormat.ASCII,
                        SendCount = 1,
                        SendInterval = 0,
                        DetailedInfo = "UDP消息发送成功，共 1 次"
                    },
                    new TestResult
                    {
                        Protocol = ProtocolType.TCP,
                        Status = TestStatus.Success,
                        Message = "Test message 2",
                        Target = "TCP www.baidu.com:80",
                        Format = MessageFormat.ASCII,
                        SendCount = 1,
                        SendInterval = 0,
                        DetailedInfo = "TCP消息发送成功，共 1 次"
                    }
                };

                var reportPath = await reportService.ExportReportAsync(testResults, "控制台测试报告");
                Console.WriteLine($"测试报告已导出到: {reportPath}");

                // 尝试导入报告
                var importedReport = await reportService.ImportReportAsync(reportPath);
                Console.WriteLine($"成功导入报告: {importedReport.Title}");
                Console.WriteLine($"报告包含 {importedReport.Results.Count} 条测试记录");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"报告测试失败: {ex.Message}");
            }

            Console.WriteLine("\n测试完成！按任意键退出...");
            Console.ReadKey();
        }
    }
}
