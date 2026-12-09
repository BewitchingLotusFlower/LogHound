using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace LogHound.Core;

public static class LogParser
{
    private const string TimeFormat = "dd/MMM/yyyy:HH:mm:ss zzz";

    private static readonly Regex LogLine = new(
        """
        \A
        (?<ip>[0-9A-Fa-f:.]+) \x20 - \x20 - \x20
        \[(?<time>[^\]\r\n]+ \x20 [+-][0-9]{2}:?[0-9]{2})\] \x20
        "(?<method>[!#$%&'*+.^_`|~0-9A-Za-z-]+) \x20
        (?<path>[^"\s\p{Cc}]+) \x20 HTTP/[0-9]+(?:\.[0-9]+)?" \x20
        (?<status>[1-5][0-9]{2}) \x20 (?:[0-9]+|-)
        \z
        """,
        RegexOptions.IgnorePatternWhitespace | RegexOptions.NonBacktracking);

    public static LogEntry? Parse(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        var match = LogLine.Match(line);
        if (!match.Success)
        {
            return null;
        }

        var ip = match.Groups["ip"].Value;
        // TryParse also accepts legacy IPv4 numbers such as "123".
        if (!IPAddress.TryParse(ip, out var address) ||
            (address.AddressFamily == AddressFamily.InterNetwork && ip != address.ToString()))
        {
            return null;
        }

        if (!DateTimeOffset.TryParseExact(match.Groups["time"].ValueSpan, TimeFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ||
            !int.TryParse(match.Groups["status"].ValueSpan, NumberStyles.None,
                CultureInfo.InvariantCulture, out var status))
        {
            return null;
        }

        return new LogEntry(ip, time, match.Groups["method"].Value, match.Groups["path"].Value, status);
    }
}
