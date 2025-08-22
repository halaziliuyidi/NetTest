using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace NetTest.Models
{
    public partial class TestResult : ObservableObject
    {
        [ObservableProperty]
        private DateTime timestamp;

        [ObservableProperty]
        private ProtocolType protocol;

        [ObservableProperty]
        private TestStatus status;

        [ObservableProperty]
        private string message;

        [ObservableProperty]
        private string detailedInfo;

        [ObservableProperty]
        private string target;

        [ObservableProperty]
        private MessageFormat format;

        [ObservableProperty]
        private int sendCount;

        [ObservableProperty]
        private int sendInterval;

        public TestResult()
        {
            Timestamp = DateTime.Now;
            Message = string.Empty;
            DetailedInfo = string.Empty;
            Target = string.Empty;
        }

        public string StatusText => Status switch
        {
            TestStatus.Success => "发送成功",
            TestStatus.Failed => "发送失败",
            TestStatus.InProgress => "发送中",
            TestStatus.Cancelled => "已取消",
            _ => "未知"
        };

        public string ShortMessage => Message.Length > 50 ? Message[..47] + "..." : Message;
    }
}
