namespace LogHound.Core;

public class ScanDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        int threshold,
        TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);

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

        var findings = new List<Finding>();

        // 1. Учитываются только записи со Status = 404, группируем по IP
        var groupedByIp = entries
            .Where(e => e.Status == 404)
            .GroupBy(e => e.Ip);

        foreach (var group in groupedByIp)
        {
            // 2. Упорядочиваем по времени
            var ordered = group
                .OrderBy(e => e.Timestamp)
                .ToList();

            if (ordered.Count < threshold)
            {
                continue;
            }

            // 3. Скользящее окно с подсчётом уникальных путей (повторные запросы к одному пути считаются один раз)
            int bestUniqueCount = 0;
            int bestStartIndex = -1;
            int bestEndIndex = -1;

            var pathCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int left = 0;

            for (int right = 0; right < ordered.Count; right++)
            {
                var rightPath = ordered[right].Path;
                pathCounts[rightPath] = pathCounts.GetValueOrDefault(rightPath) + 1;

                while (ordered[right].Timestamp - ordered[left].Timestamp > window)
                {
                    var leftPath = ordered[left].Path;
                    if (pathCounts[leftPath] == 1)
                    {
                        pathCounts.Remove(leftPath);
                    }
                    else
                    {
                        pathCounts[leftPath]--;
                    }
                    left++;
                }

                int currentUniquePaths = pathCounts.Count;
                if (currentUniquePaths >= threshold && currentUniquePaths > bestUniqueCount)
                {
                    bestUniqueCount = currentUniquePaths;
                    bestStartIndex = left;
                    bestEndIndex = right;
                }
            }

            // 4. Для каждого IP возвращается не более одного Finding
            if (bestUniqueCount >= threshold)
            {
                findings.Add(new Finding(
                    Ip: group.Key,
                    Count: bestUniqueCount,
                    First: ordered[bestStartIndex].Timestamp,
                    Last: ordered[bestEndIndex].Timestamp));
            }
        }

        return findings;
    }
}
