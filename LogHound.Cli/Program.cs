using LogHound.Core;

namespace LogHound.Cli;

internal class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            Console.Error.WriteLine("Ошибка: не указан путь к файлу логов.");
            Console.Error.WriteLine("Использование: LogHound.Cli <путь_к_файлу>");
            return 1;
        }

        string filePath = args[0];

        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"Ошибка: файл не найден по пути '{filePath}'.");
            return 2;
        }

        long totalLines = 0;
        long parsedLines = 0;
        long unparsedLines = 0;

        try
        {
            var parser = new LogParser();

            foreach (string line in File.ReadLines(filePath))
            {
                totalLines++;

                // Если ваш метод статический или называется TryParse, адаптируйте вызов здесь
                var entry = parser.Parse(line);

                if (entry is not null)
                {
                    parsedLines++;
                }
                else
                {
                    unparsedLines++;
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Ошибка: недостаточно прав для чтения файла '{filePath}'.");
            return 3;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Ошибка ввода-вывода при чтении файла: {ex.Message}");
            return 4;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Непредвиденная ошибка при обработке файла: {ex.Message}");
            return 5;
        }

        Console.WriteLine($"Всего строк: {totalLines}");
        Console.WriteLine($"Разобрано: {parsedLines}");
        Console.WriteLine($"Не разобрано: {unparsedLines}");

        return 0;
    }
}
