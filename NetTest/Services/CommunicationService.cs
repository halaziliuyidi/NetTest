using System;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Ports;
using NetTest.Models;
using ProtocolType = NetTest.Models.ProtocolType;

namespace NetTest.Services
{
    public interface ICommunicationService
    {
        Task<TestResult> SendMessageAsync(TestConfiguration config, CancellationToken cancellationToken = default, IProgress<int>? progress = null);
    }

    public class CommunicationService : ICommunicationService
    {
        public async Task<TestResult> SendMessageAsync(TestConfiguration config, CancellationToken cancellationToken = default, IProgress<int>? progress = null)
        {
            var result = new TestResult
            {
                Protocol = config.SelectedProtocol,
                Target = GetTarget(config),
                Format = config.MessageFormat,
                SendCount = config.SendCount,
                SendInterval = config.SendInterval,
                Message = config.Message,
                Status = TestStatus.InProgress
            };

            try
            {
                switch (config.SelectedProtocol)
                {
                    case ProtocolType.UDP:
                        await SendUdpMessageAsync(config, result, cancellationToken, progress);
                        break;
                    case ProtocolType.TCP:
                        await SendTcpMessageAsync(config, result, cancellationToken, progress);
                        break;
                    case ProtocolType.Serial:
                        await SendSerialMessageAsync(config, result, cancellationToken, progress);
                        break;
                }
            }
            catch (Exception ex)
            {
                result.Status = TestStatus.Failed;
                result.DetailedInfo = $"发送失败: {ex.Message}";
            }

            return result;
        }

        private async Task SendUdpMessageAsync(TestConfiguration config, TestResult result, CancellationToken cancellationToken, IProgress<int>? progress)
        {
            UdpClient? udpClient = null;
            var details = new StringBuilder();
            
            try
            {
                udpClient = new UdpClient();
                var data = ConvertMessage(config.Message, config.MessageFormat);
                var endpoint = new IPEndPoint(IPAddress.Parse(config.TargetIp), config.Port);

                details.AppendLine($"UDP目标: {config.TargetIp}:{config.Port}");
                details.AppendLine($"消息格式: {config.MessageFormat}");
                if (config.MessageFormat == MessageFormat.HEX)
                {
                    details.AppendLine($"发送数据 (HEX): {BitConverter.ToString(data)}");
                }
                else
                {
                    details.AppendLine($"发送数据 (ASCII): {config.Message}");
                }

                var successCount = 0;
                var errors = new StringBuilder();

                for (int i = 0; i < config.SendCount; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    try
                    {
                        var sentBytes = await udpClient.SendAsync(data, data.Length, endpoint);
                        successCount++;
                        details.AppendLine($"第 {i + 1} 次发送成功，发送 {sentBytes} 字节 - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                        
                        // 报告进度
                        progress?.Report(i + 1);
                        
                        if (i < config.SendCount - 1 && config.SendInterval > 0)
                        {
                            await Task.Delay(config.SendInterval, cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        var errorMsg = ex switch
                        {
                            SocketException sockEx => sockEx.SocketErrorCode switch
                            {
                                SocketError.HostNotFound => "找不到目标主机",
                                SocketError.NetworkUnreachable => "网络不可达",
                                SocketError.MessageSize => "消息太大",
                                _ => $"网络错误: {sockEx.Message}"
                            },
                            _ => ex.Message
                        };
                        
                        errors.AppendLine($"第 {i + 1} 次发送失败: {errorMsg} - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                        details.AppendLine($"第 {i + 1} 次发送失败: {errorMsg}");
                    }
                }

                // 无论成功失败都要设置结果状态和详细信息
                if (successCount == config.SendCount)
                {
                    result.Status = TestStatus.Success;
                    result.DetailedInfo = $"UDP消息发送成功，共 {successCount} 次\n发送详情:\n{details}";
                }
                else if (successCount > 0)
                {
                    result.Status = TestStatus.Failed;
                    result.DetailedInfo = $"UDP发送部分失败，成功 {successCount}/{config.SendCount} 次\n发送详情:\n{details}\n错误详情:\n{errors}";
                }
                else
                {
                    result.Status = TestStatus.Failed;
                    result.DetailedInfo = $"UDP发送完全失败，成功 0/{config.SendCount} 次\n发送详情:\n{details}\n错误详情:\n{errors}";
                }
            }
            catch (Exception ex)
            {
                result.Status = TestStatus.Failed;
                result.DetailedInfo = $"UDP发送初始化失败: {ex.Message}\n尝试详情:\n{details}";
            }
            finally
            {
                udpClient?.Close();
                udpClient?.Dispose();
            }
        }

        private async Task SendTcpMessageAsync(TestConfiguration config, TestResult result, CancellationToken cancellationToken, IProgress<int>? progress)
        {
            var data = ConvertMessage(config.Message, config.MessageFormat);
            var successCount = 0;
            var errors = new StringBuilder();
            var details = new StringBuilder();

            for (int i = 0; i < config.SendCount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                TcpClient? tcpClient = null;
                try
                {
                    tcpClient = new TcpClient();
                    
                    // 设置连接超时
                    var connectTask = tcpClient.ConnectAsync(config.TargetIp, config.Port);
                    var timeoutTask = Task.Delay(5000); // 5秒超时
                    
                    var completedTask = await Task.WhenAny(connectTask, timeoutTask);
                    
                    if (completedTask == timeoutTask)
                    {
                        throw new TimeoutException($"连接到 {config.TargetIp}:{config.Port} 超时");
                    }
                    
                    if (connectTask.IsFaulted)
                    {
                        throw connectTask.Exception?.InnerException ?? new Exception("连接失败");
                    }
                    
                    var stream = tcpClient.GetStream();
                    await stream.WriteAsync(data, 0, data.Length);
                    await stream.FlushAsync();
                    
                    successCount++;
                    details.AppendLine($"第 {i + 1} 次发送成功 - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                    
                    // 报告进度
                    progress?.Report(i + 1);
                    
                    if (i < config.SendCount - 1 && config.SendInterval > 0)
                    {
                        await Task.Delay(config.SendInterval, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    var errorMsg = ex switch
                    {
                        SocketException sockEx => sockEx.SocketErrorCode switch
                        {
                            SocketError.ConnectionRefused => "目标主机拒绝连接（端口可能未开放）",
                            SocketError.HostNotFound => "找不到目标主机",
                            SocketError.NetworkUnreachable => "网络不可达",
                            SocketError.TimedOut => "连接超时",
                            _ => $"网络错误: {sockEx.Message}"
                        },
                        TimeoutException => "连接超时",
                        _ => ex.Message
                    };
                    
                    errors.AppendLine($"第 {i + 1} 次发送失败: {errorMsg} - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                    details.AppendLine($"第 {i + 1} 次发送失败: {errorMsg}");
                }
                finally
                {
                    tcpClient?.Close();
                    tcpClient?.Dispose();
                }
            }

            // 无论成功失败都要设置结果状态和详细信息
            if (successCount == config.SendCount)
            {
                result.Status = TestStatus.Success;
                result.DetailedInfo = $"TCP消息发送成功，共 {successCount} 次\n发送详情:\n{details}";
            }
            else if (successCount > 0)
            {
                result.Status = TestStatus.Failed;
                result.DetailedInfo = $"TCP发送部分失败，成功 {successCount}/{config.SendCount} 次\n发送详情:\n{details}\n错误详情:\n{errors}";
            }
            else
            {
                result.Status = TestStatus.Failed;
                result.DetailedInfo = $"TCP发送完全失败，成功 0/{config.SendCount} 次\n错误详情:\n{errors}";
            }
        }

        private async Task SendSerialMessageAsync(TestConfiguration config, TestResult result, CancellationToken cancellationToken, IProgress<int>? progress)
        {
            SerialPort? serialPort = null;
            var details = new StringBuilder();
            
            try
            {
                serialPort = new SerialPort(config.SelectedComPort, config.BaudRate);
                
                // 设置串口参数
                serialPort.DataBits = 8;
                serialPort.StopBits = StopBits.One;
                serialPort.Parity = Parity.None;
                serialPort.ReadTimeout = 1000;
                serialPort.WriteTimeout = 1000;
                
                details.AppendLine($"尝试打开串口: {config.SelectedComPort}");
                details.AppendLine($"波特率: {config.BaudRate}, 数据位: 8, 停止位: 1, 校验: 无");
                
                serialPort.Open();
                details.AppendLine($"串口打开成功 - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");

                var data = ConvertMessage(config.Message, config.MessageFormat);
                var successCount = 0;
                var errors = new StringBuilder();

                for (int i = 0; i < config.SendCount; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    try
                    {
                        if (!serialPort.IsOpen)
                        {
                            throw new InvalidOperationException("串口已关闭");
                        }
                        
                        if (config.MessageFormat == MessageFormat.HEX)
                        {
                            serialPort.Write(data, 0, data.Length);
                            details.AppendLine($"第 {i + 1} 次发送成功 (HEX: {BitConverter.ToString(data)}) - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                        }
                        else
                        {
                            serialPort.Write(config.Message);
                            details.AppendLine($"第 {i + 1} 次发送成功 (ASCII: {config.Message}) - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                        }
                        
                        successCount++;
                        
                        // 报告进度
                        progress?.Report(i + 1);
                        
                        if (i < config.SendCount - 1 && config.SendInterval > 0)
                        {
                            await Task.Delay(config.SendInterval, cancellationToken);
                        }
                    }
                    catch (Exception ex)
                    {
                        var errorMsg = ex switch
                        {
                            InvalidOperationException => "串口操作失败（串口可能已断开）",
                            TimeoutException => "串口写入超时",
                            UnauthorizedAccessException => "串口访问被拒绝（可能被其他程序占用）",
                            _ => ex.Message
                        };
                        
                        errors.AppendLine($"第 {i + 1} 次发送失败: {errorMsg} - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                        details.AppendLine($"第 {i + 1} 次发送失败: {errorMsg}");
                    }
                }

                // 无论成功失败都要设置结果状态和详细信息
                if (successCount == config.SendCount)
                {
                    result.Status = TestStatus.Success;
                    result.DetailedInfo = $"串口消息发送成功，共 {successCount} 次\n协议: {config.SerialProtocol}\n发送详情:\n{details}";
                }
                else if (successCount > 0)
                {
                    result.Status = TestStatus.Failed;
                    result.DetailedInfo = $"串口发送部分失败，成功 {successCount}/{config.SendCount} 次\n发送详情:\n{details}\n错误详情:\n{errors}";
                }
                else
                {
                    result.Status = TestStatus.Failed;
                    result.DetailedInfo = $"串口发送完全失败，成功 0/{config.SendCount} 次\n发送详情:\n{details}\n错误详情:\n{errors}";
                }
            }
            catch (Exception ex)
            {
                var errorMsg = ex switch
                {
                    UnauthorizedAccessException => $"无法访问串口 {config.SelectedComPort}（可能被其他程序占用）",
                    ArgumentException => $"串口参数无效: {ex.Message}",
                    InvalidOperationException => $"串口操作失败: {ex.Message}",
                    _ => $"串口连接失败: {ex.Message}"
                };
                
                result.Status = TestStatus.Failed;
                result.DetailedInfo = $"{errorMsg}\n尝试详情:\n{details}";
                details.AppendLine($"串口打开失败: {errorMsg} - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
            }
            finally
            {
                try
                {
                    if (serialPort?.IsOpen == true)
                    {
                        serialPort.Close();
                        details.AppendLine($"串口已关闭 - 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss.ffffff}");
                    }
                }
                catch (Exception ex)
                {
                    details.AppendLine($"关闭串口时出错: {ex.Message}");
                }
                
                serialPort?.Dispose();
            }
        }

        private byte[] ConvertMessage(string message, MessageFormat format)
        {
            return format switch
            {
                MessageFormat.HEX => ConvertHexStringToBytes(message),
                MessageFormat.ASCII => Encoding.ASCII.GetBytes(message),
                _ => Encoding.UTF8.GetBytes(message)
            };
        }

        private byte[] ConvertHexStringToBytes(string hex)
        {
            try
            {
                // 移除空格和非十六进制字符
                hex = hex.Replace(" ", "").Replace("-", "").Replace("\r", "").Replace("\n", "").Replace("\t", "");
                
                if (string.IsNullOrEmpty(hex))
                    throw new ArgumentException("十六进制字符串不能为空");
                
                if (hex.Length % 2 != 0)
                    throw new ArgumentException("十六进制字符串长度必须是偶数");

                // 验证是否都是有效的十六进制字符
                foreach (char c in hex)
                {
                    if (!Uri.IsHexDigit(c))
                        throw new ArgumentException($"包含无效的十六进制字符: '{c}'");
                }

                var bytes = new byte[hex.Length / 2];
                for (int i = 0; i < hex.Length; i += 2)
                {
                    bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
                }
                return bytes;
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"十六进制字符串转换失败: {ex.Message}", ex);
            }
        }

        private string GetTarget(TestConfiguration config)
        {
            return config.SelectedProtocol switch
            {
                ProtocolType.UDP => $"UDP {config.TargetIp}:{config.Port}",
                ProtocolType.TCP => $"TCP {config.TargetIp}:{config.Port}",
                ProtocolType.Serial => $"串口 {config.SelectedComPort} ({config.SerialProtocol})",
                _ => "未知"
            };
        }
    }
}
