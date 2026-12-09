namespace LogHound.Core;

public sealed class LogEntry
{
    public readonly string Ip;
    public readonly DateTimeOffset Time;
    public readonly string Method;
    public readonly string Path;
    public readonly int Status;

    public LogEntry(string ip, DateTimeOffset time, string method, string path, int status)
    {
        Ip = ip;
        Time = time;
        Method = method;
        Path = path;
        Status = status;
    }
}
