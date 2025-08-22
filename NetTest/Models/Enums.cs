namespace NetTest.Models
{
    public enum ProtocolType
    {
        UDP,
        TCP,
        Serial
    }

    public enum MessageFormat
    {
        HEX,
        ASCII
    }

    public enum TestStatus
    {
        Success,
        Failed,
        InProgress,
        Cancelled
    }

    public enum SerialProtocol
    {
        RS232,
        RS485,
        RS422
    }
}
