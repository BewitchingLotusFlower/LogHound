sing LogHound.Core;

namespace LogHound.Tests;

public class FailedRequestDetectorTests
{
    private readonly FailedRequestDetector detector = new();
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;

    private static LogEntry Entry(int second, int status = 401, string ip = "10.0.0.1") =>
        new(ip, Start.AddSeconds(second), "GET", "/", status);

    private IReadOnlyList<Finding> Detect(params LogEntry[] entries) =>
        detector.Detect(entries, new HashSet<int> { 401 }, 3, TimeSpan.FromSeconds(60));

    [Fact]
    public void ExactThresholdAndWindowBoundary_AreIncluded()
    {
        var finding = Assert.Single(Detect(Entry(0), Entry(30), Entry(60)));
        Assert.Equal(3, finding.Count);
        Assert.Equal(Start, finding.First);
        Assert.Equal(Start.AddSeconds(60), finding.Last);
    }

    [Fact]
    public void OneBelowThreshold_ReturnsNothing() =>
        Assert.Empty(Detect(Entry(0), Entry(1)));

    [Fact]
    public void SpanExceedsWindow_ReturnsNothing() =>
        Assert.Empty(Detect(Entry(0), Entry(30), Entry(61)));

    [Fact]
    public void TwoIps_OnlyOneReachesThreshold()
    {
        var finding = Assert.Single(Detect(Entry(0), Entry(1, ip: "10.0.0.2"), Entry(2), Entry(3)));
        Assert.Equal("10.0.0.1", finding.Ip);
        Assert.Equal(3, finding.Count);
    }

    [Fact]
    public void UnsortedInput_IsOrderedBeforeScanning()
    {
        var finding = Assert.Single(Detect(Entry(55), Entry(1000), Entry(15), Entry(30)));
        Assert.Equal(Start.AddSeconds(15), finding.First);
        Assert.Equal(Start.AddSeconds(55), finding.Last);
    }

    [Fact]
    public void SelectedCodes_AreCountedTogether()
    {
        LogEntry[] entries = [Entry(0), Entry(1, 403), Entry(2, 200), Entry(3)];
        var both = detector.Detect(entries, new HashSet<int> { 401, 403 }, 3, TimeSpan.FromMinutes(1));
        Assert.Equal(3, Assert.Single(both).Count);
        Assert.Empty(Detect(entries));
    }
}
