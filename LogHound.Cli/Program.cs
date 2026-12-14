using System.Globalization;
using System.Text;
using System.Text.Json;
using LogHound.Core;

if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]) || args[0].StartsWith("--"))
{
    Console.Error.WriteLine("Укажите путь к файлу лога первым аргументом.");
    return 1;
}

var path = args[0];

// Значения по умолчанию
var mode = "failed";
var format = "text";
var codes = new HashSet<int> { 401 };
var threshold = 5;
var windowSeconds = 60;
string? reportPath = null;

// Разбор параметров командной строки
for (int i = 1; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--mode":
            if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
            {
                Console.Error.WriteLine("Не указано значение для параметра --mode (ожидается failed или scan).");
                return 1;
            }

            var modeValue = args[++i].Trim().ToLowerInvariant();
            if (modeValue is not ("failed" or "scan"))
            {
                Console.Error.WriteLine($"Некорректный режим работы в --mode: «{modeValue}». Допустимые значения: failed, scan.");
                return 1;
            }
            mode = modeValue;
            break;

        case "--format":
            if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
            {
                Console.Error.WriteLine("Не указано значение для параметра --format (ожидается text или json).");
                return 1;
            }

            var formatValue = args[++i].Trim().ToLowerInvariant();
            if (formatValue is not ("text" or "json"))
            {
                Console.Error.WriteLine($"Неизвестный формат вывода в --format: «{formatValue}». Допустимые значения: text, json.");
                return 1;
            }
            format = formatValue;
            break;

        case "--codes":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("Не указано значение для параметра --codes.");
                return 1;
            }

            var rawCodes = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (rawCodes.Length == 0)
            {
                Console.Error.WriteLine("Параметр --codes не может быть пустым.");
                return 1;
            }

            codes.Clear();
            foreach (var rawCode in rawCodes)
            {
                if (!int.TryParse(rawCode, out var code))
                {
                    Console.Error.WriteLine($"Некорректный код ответа в --codes: «{rawCode}».");
                    return 1;
                }
                codes.Add(code);
            }
            break;

        case "--threshold":
            if (i + 1 >= args.Length || !int.TryParse(args[++i], out threshold))
            {
                Console.Error.WriteLine("Параметр --threshold должен быть целым числом.");
                return 1;
            }
            if (threshold < 1)
            {
                Console.Error.WriteLine("Параметр --threshold не может быть меньше 1.");
                return 1;
            }
            break;

        case "--window":
            if (i + 1 >= args.Length || !int.TryParse(args[++i], out windowSeconds))
            {
                Console.Error.WriteLine("Параметр --window должен быть целым числом.");
                return 1;
            }
            if (windowSeconds < 0)
            {
                Console.Error.WriteLine("Параметр --window не может быть отрицательным.");
                return 1;
            }
            break;

        case "--report":
            if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
            {
                Console.Error.WriteLine("Не указан путь к файлу для параметра --report.");
                return 1;
            }
            reportPath = args[++i];
            break;

        default:
            Console.Error.WriteLine($"Неизвестный параметр: «{args[i]}».");
            return 1;
    }
}

long total = 0;
long parsed = 0;
var entries = new List<LogEntry>();

try
{
    foreach (var line in File.ReadLines(path))
    {
        total++;
        var entry = LogParser.Parse(line);
        if (entry is not null)
        {
            parsed++;
            entries.Add(entry);
        }
    }
}
catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
{
    Console.Error.WriteLine($"Файл не найден: {path}");
    return 1;
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                    or ArgumentException or NotSupportedException)
{
    Console.Error.WriteLine($"Не удалось прочитать файл «{path}»: {exception.Message}");
    return 1;
}

var window = TimeSpan.FromSeconds(windowSeconds);
IReadOnlyList<Finding> findings = mode == "scan"
    ? new ScanDetector().Detect(entries, threshold, window)
    : new FailedRequestDetector().Detect(entries, codes, threshold, window);

if (format == "json")
{
    var jsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    Console.WriteLine(JsonSerializer.Serialize(findings, jsonOptions));
}
else
{
    Console.WriteLine($"Всего строк: {total}");
    Console.WriteLine($"Разобрано: {parsed}");
    Console.WriteLine($"Не разобрано: {total - parsed}");

    if (findings.Count == 0)
    {
        Console.WriteLine("Подозрительной активности не найдено");
    }
    else
    {
        Console.WriteLine($"Найдено аномалий: {findings.Count}");
        foreach (var finding in findings)
        {
            Console.WriteLine($"{finding.Ip} — {finding.Count} запросов ({finding.First:O} .. {finding.Last:O})");
        }
    }
}

if (reportPath is not null)
{
    try
    {
        using var writer = new StreamWriter(reportPath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.WriteLine("ip,count,first,last");

        foreach (var finding in findings)
        {
            var first = finding.First.ToString("O", CultureInfo.InvariantCulture);
            var last = finding.Last.ToString("O", CultureInfo.InvariantCulture);
            writer.WriteLine($"{finding.Ip},{finding.Count},{first},{last}");
        }
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                        or ArgumentException or NotSupportedException)
    {
        Console.Error.WriteLine($"Не удалось записать отчёт в файл «{reportPath}»: {exception.Message}");
        return 1;
    }
}

return 0;
