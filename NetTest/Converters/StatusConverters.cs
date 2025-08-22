using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using NetTest.Models;

namespace NetTest.Converters
{
    public class StatusToBrushConverter : IValueConverter
    {
        public static readonly StatusToBrushConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is TestStatus status)
            {
                return status switch
                {
                    TestStatus.Success => new SolidColorBrush(Color.FromRgb(34, 197, 94)),    // Green
                    TestStatus.Failed => new SolidColorBrush(Color.FromRgb(239, 68, 68)),     // Red
                    TestStatus.InProgress => new SolidColorBrush(Color.FromRgb(59, 130, 246)), // Blue
                    TestStatus.Cancelled => new SolidColorBrush(Color.FromRgb(156, 163, 175)), // Gray
                    _ => new SolidColorBrush(Color.FromRgb(156, 163, 175))
                };
            }
            return new SolidColorBrush(Color.FromRgb(156, 163, 175));
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class StatusToIconConverter : IValueConverter
    {
        public static readonly StatusToIconConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is TestStatus status)
            {
                return status switch
                {
                    TestStatus.Success => "✓",
                    TestStatus.Failed => "✗",
                    TestStatus.InProgress => "⏳",
                    TestStatus.Cancelled => "⏸",
                    _ => "?"
                };
            }
            return "?";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ProtocolEqualityConverter : IValueConverter
    {
        public static readonly ProtocolEqualityConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is ProtocolType protocol && parameter is ProtocolType target)
            {
                return protocol == target;
            }
            return false;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ProtocolToIndexConverter : IValueConverter
    {
        public static readonly ProtocolToIndexConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is ProtocolType protocol)
            {
                return protocol switch
                {
                    ProtocolType.UDP => 0,
                    ProtocolType.TCP => 1,
                    ProtocolType.Serial => 2,
                    _ => 0
                };
            }
            return 0;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int index)
            {
                return index switch
                {
                    0 => ProtocolType.UDP,
                    1 => ProtocolType.TCP,
                    2 => ProtocolType.Serial,
                    _ => ProtocolType.UDP
                };
            }
            return ProtocolType.UDP;
        }
    }

    public class SerialProtocolToIndexConverter : IValueConverter
    {
        public static readonly SerialProtocolToIndexConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is SerialProtocol protocol)
            {
                return protocol switch
                {
                    SerialProtocol.RS232 => 0,
                    SerialProtocol.RS485 => 1,
                    SerialProtocol.RS422 => 2,
                    _ => 0
                };
            }
            return 0;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int index)
            {
                return index switch
                {
                    0 => SerialProtocol.RS232,
                    1 => SerialProtocol.RS485,
                    2 => SerialProtocol.RS422,
                    _ => SerialProtocol.RS232
                };
            }
            return SerialProtocol.RS232;
        }
    }

    public class MessageFormatToIndexConverter : IValueConverter
    {
        public static readonly MessageFormatToIndexConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is MessageFormat format)
            {
                return format switch
                {
                    MessageFormat.ASCII => 0,
                    MessageFormat.HEX => 1,
                    _ => 0
                };
            }
            return 0;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int index)
            {
                return index switch
                {
                    0 => MessageFormat.ASCII,
                    1 => MessageFormat.HEX,
                    _ => MessageFormat.ASCII
                };
            }
            return MessageFormat.ASCII;
        }
    }
}
