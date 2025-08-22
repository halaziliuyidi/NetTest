using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("发送UDP测试消息...");
        
        using var udpClient = new UdpClient();
        var endpoint = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 8080);
        
        var messages = new[] { 
            "Hello UDP Server!", 
            "Hello UDP Server!", 
            "Hello UDP Server!",
            "Hello HEX" 
        };
        
        foreach (var message in messages)
        {
            try
            {
                var data = Encoding.UTF8.GetBytes(message);
                await udpClient.SendAsync(data, data.Length, endpoint);
                Console.WriteLine($"已发送: {message}");
                await Task.Delay(1000);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发送失败: {ex.Message}");
            }
        }
        
        Console.WriteLine("UDP测试完成");
    }
}
