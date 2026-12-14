namespace LogHound.Core;

public class FailedRequestDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        ISet<int> codes,
        int threshold,
        TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(codes);

        if (threshold < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(threshold),
                threshold,
                "Порог срабатывания должен быть не меньше 1.");
        }

        if (window < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(window),
                window,
                "Временное окно не может быть отрицательным.");
        }

        if (codes.Count == 0)
        {
            return Array.Empty<Finding>();
        }

        var findings = new List<Finding>();

        var groupedByIp = entries
            .Where(e => codes.Contains(e.Status))
            .GroupBy(e => e.Ip);

        foreach (var group in groupedByIp)
        {
            var ordered = group
                .OrderBy(e => e.Timestamp)
                .ToList();

            if (ordered.Count < threshold)
            {
                continue;
            }

            int bestCount = 0;
            int bestStartIndex = -1;
            int bestEndIndex = -1;

            int left = 0;
            for (int right = 0; right < ordered.Count; right++)
            {
                while (ordered[right].Timestamp - ordered[left].Timestamp > window)
                {
                    left++;
                }

                int currentCount = right - left + 1;
                if (currentCount >= threshold && currentCount > bestCount)
                {
                    bestCount = currentCount;
                    bestStartIndex = left;
                    bestEndIndex = right;
                }
            }

            if (bestCount >= threshold)
            {
                findings.Add(new Finding(
                    Ip: group.Key,
                    Count: bestCount,
                    First: ordered[bestStartIndex].Timestamp,
                    Last: ordered[bestEndIndex].Timestamp));
            }
        }

        return findings;
    }
}
