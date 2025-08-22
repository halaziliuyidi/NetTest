using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel;

namespace NetTest.Models
{
    public partial class TestConfiguration : ObservableValidator
    {
        [ObservableProperty]
        private ProtocolType selectedProtocol;

        // Network settings
        [ObservableProperty]
        [Required(ErrorMessage = "请输入目标IP地址")]
        private string targetIp = "127.0.0.1";

        [ObservableProperty]
        [Range(1, 65535, ErrorMessage = "端口号必须在1-65535之间")]
        private int port = 8080;

        // Serial settings
        [ObservableProperty]
        private string selectedComPort = "COM1";

        [ObservableProperty]
        private int baudRate = 9600;

        [ObservableProperty]
        private SerialProtocol serialProtocol;

        // Message settings
        [ObservableProperty]
        [Required(ErrorMessage = "请输入发送消息")]
        private string message = string.Empty;

        [ObservableProperty]
        private MessageFormat messageFormat;

        [ObservableProperty]
        [Range(1, 10000, ErrorMessage = "发送次数必须在1-10000之间")]
        private int sendCount = 1;

        [ObservableProperty]
        [Range(0, 60000, ErrorMessage = "发送间隔必须在0-60000毫秒之间")]
        private int sendInterval = 1000;

        public List<string> AvailableComPorts { get; set; } = new();
        public List<int> AvailableBaudRates { get; set; } = new() { 9600, 19200, 38400, 57600, 115200 };
    }
}
