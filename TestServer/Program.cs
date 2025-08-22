using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace NetTest.TestServer
{
    public class SimpleUdpServer
    {
        private UdpClient _udpClient;
        private bool _isRunning;
        private IPEndPoint _endPoint;

        public SimpleUdpServer(int port = 8080)
        {
            _endPoint = new IPEndPoint(IPAddress.Any, port);
            _udpClient = new UdpClient(_endPoint);
        }

        public async Task StartAsync()
        {
            _isRunning = true;
            Console.WriteLine($"UDP Server started on port {_endPoint.Port}");

            while (_isRunning)
            {
                try
                {
                    var result = await _udpClient.ReceiveAsync();
                    var message = Encoding.UTF8.GetString(result.Buffer);
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Received from {result.RemoteEndPoint}: {message}");
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                    {
                        Console.WriteLine($"Error: {ex.Message}");
                    }
                }
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _udpClient?.Close();
            Console.WriteLine("UDP Server stopped");
        }
    }

    class Program
    {
        static async Task Main(string[] args)
        {
            var server = new SimpleUdpServer(8080);
            
            Console.WriteLine("Starting UDP test server...");
            Console.WriteLine("Press any key to stop");

            var serverTask = server.StartAsync();
            
            Console.ReadKey();
            
            server.Stop();
            await serverTask;
        }
    }
}
