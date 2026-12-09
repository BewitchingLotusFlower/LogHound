using LogHound.Core;

if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
{
    Console.Error.WriteLine("Укажите путь к файлу лога первым аргументом.");
    return 1;
}

var path = args[0];
long total = 0;
long parsed = 0;

try
{
    foreach (var line in File.ReadLines(path))
    {
        total++;
        if (LogParser.Parse(line) is not null)
        {
            parsed++;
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

Console.WriteLine($"Всего строк: {total}");
Console.WriteLine($"Разобрано: {parsed}");
Console.WriteLine($"Не разобрано: {total - parsed}");
return 0;
