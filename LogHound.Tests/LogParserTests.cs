using System.Globalization;
using LogHound.Core;

namespace LogHound.Tests;

public class LogParserTests
{
    [Theory]
    [InlineData(
        """192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 200 1024""",
        "192.168.1.5", "2026-12-01T10:15:32+03:00", "GET", "/index.html", 200)]
    [InlineData(
        """2001:db8::7 - - [29/Feb/2024:23:59:58 -0330] "POST /login?next=%2F HTTP/2" 401 -""",
        "2001:db8::7", "2024-02-29T23:59:58-03:30", "POST", "/login?next=%2F", 401)]
    [InlineData(
        """203.0.113.8 - - [12/Jul/2025:08:09:10 +05:30] "M-SEARCH * HTTP/1.1" 204 0""",
        "203.0.113.8", "2025-07-12T08:09:10+05:30", "M-SEARCH", "*", 204)]
    public void Parse_ValidLine_FillsEveryField(
        string line, string ip, string time, string method, string path, int status)
    {
        var entry = Assert.IsType<LogEntry>(LogParser.Parse(line));
        var expectedTime = DateTimeOffset.Parse(time, CultureInfo.InvariantCulture);

        Assert.Equal(ip, entry.Ip);
        Assert.Equal(expectedTime, entry.Time);
        Assert.Equal(expectedTime.Offset, entry.Time.Offset);
        Assert.Equal(method, entry.Method);
        Assert.Equal(path, entry.Path);
        Assert.Equal(status, entry.Status);
    }

    [Fact]
    public void Parse_EmptyLine_ReturnsNull()
    {
        Assert.Null(LogParser.Parse(string.Empty));
    }

    [Theory]
    [InlineData("это не строка лога")]
    [InlineData("GET /index.html 200")]
    public void Parse_UnrelatedText_ReturnsNull(string line)
    {
        Assert.Null(LogParser.Parse(line));
    }

    [Theory]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index""")]
    [InlineData("""10.0.0.7 - - [01/Dec/2026:10:16:01 +0300] "POST /login HTTP/1.1" 401""")]
    public void Parse_TruncatedLine_ReturnsNull(string line)
    {
        Assert.Null(LogParser.Parse(line));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("\t \t")]
    public void Parse_MissingContent_ReturnsNull(string? line)
    {
        Assert.Null(LogParser.Parse(line));
    }

    [Theory]
    [InlineData("""999.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 200 1024""")]
    [InlineData("""123 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 200 1024""")]
    [InlineData("""192.168.1.5 - - [29/Feb/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 200 1024""")]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +1500] "GET /index.html HTTP/1.1" 200 1024""")]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +033] "GET /index.html HTTP/1.1" 200 1024""")]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html FTP/1.1" 200 1024""")]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 999 1024""")]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 200 oops""")]
    [InlineData("""192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] "GET /index.html HTTP/1.1" 200 1024 extra""")]
    [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /bad\0path HTTP/1.1\" 200 1024")]
    [InlineData("192.168.1.5 - - [01/Dec/2026:10:15:32 +0300] \"GET /bad\u007Fpath HTTP/1.1\" 200 1024")]
    public void Parse_MalformedFields_ReturnsNull(string line)
    {
        Assert.Null(LogParser.Parse(line));
    }
}
