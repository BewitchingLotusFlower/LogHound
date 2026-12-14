using System.Globalization;
using System.Text;

if (args.Length < 2 || args.Length > 3)
{
    Console.Error.WriteLine("Использование: LogHound.Generator <путь_к_файлу> <число_строк> [seed]");
    return 1;
}

var filePath = args[0];

if (!int.TryParse(args[1], out var lineCount) || lineCount <= 0)
{
    Console.Error.WriteLine("Число строк должно быть положительным целым числом.");
    return 1;
}

int seed;
if (args.Length == 3)
{
    if (!int.TryParse(args[2], out seed))
    {
        Console.Error.WriteLine("Параметр seed должен быть целым числом.");
        return 1;
    }
}
else
{
    seed = Random.Shared.Next();
}

var random = new Random(seed);

// 1. Создаём пул из 20–30 уникальных IP
var ipPoolSize = random.Next(20, 31);
var ipSet = new HashSet<string>();
while (ipSet.Count < ipPoolSize)
{
    ipSet.Add($"{random.Next(10, 220)}.{random.Next(0, 256)}.{random.Next(0, 256)}.{random.Next(1, 255)}");
}
var ipPool = ipSet.ToList();

string[] methods = ["GET", "POST", "PUT", "DELETE", "PATCH"];
string[] paths =
[
    "/",
    "/index.html",
    "/api/users",
    "/api/products",
    "/api/orders",
    "/api/auth/login",
    "/api/profile",
    "/static/app.js",
    "/static/styles.css",
    "/health"
];
string[] userAgents =
[
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36",
    "Mozilla/5.0 (X11; Linux x86_64) Gecko/20100101 Firefox/133.0",
    "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_7) AppleWebKit/605.1.15 Safari/605.1.15",
    "curl/8.7.1",
    "PostmanRuntime/7.43.0"
];

// 2. Параметры серии аномалии (минимум 8 ответов 401 с одного IP в пределах 10 секунд)
var burstLength = lineCount >= 8 ? random.Next(8, Math.Min(13, lineCount + 1)) : 0;
var burstStartIndex = burstLength > 0 ? random.Next(0, lineCount - burstLength + 1) : -1;
var attackerIp = ipPool[random.Next(ipPool.Count)];

var currentTime = new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.FromHours(3));

try
{
    var fullPath = Path.GetFullPath(filePath);
    var directory = Path.GetDirectoryName(fullPath);
    if (!string.IsNullOrEmpty(directory))
    {
        Directory.CreateDirectory(directory);
    }

    using var writer = new StreamWriter(filePath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

    for (int i = 0; i < lineCount; i++)
    {
        var isAttackLine = burstLength > 0 && i >= burstStartIndex && i < burstStartIndex + burstLength;

        string ip;
        string method;
        string path;
        int statusCode;
        int responseSize;

        if (isAttackLine)
        {
            // Интервал 150–750 мс: серия из 8–12 запросов гарантированно уложится в < 10 секунд
            currentTime = currentTime.AddMilliseconds(random.Next(150, 750));

            ip = attackerIp;
            method = "POST";
            path = "/api/auth/login";
            statusCode = 401;
            responseSize = random.Next(180, 420);
        }
        else
        {
            // Обычный трафик: время монотонно возрастает от начала
            currentTime = currentTime.AddMilliseconds(random.Next(100, 2500));

            ip = ipPool[random.Next(ipPool.Count)];
            method = random.Next(100) switch
            {
                < 65 => "GET",
                < 85 => "POST",
                < 92 => "PUT",
                < 97 => "DELETE",
                _ => methods[random.Next(methods.Length)]
            };
            path = paths[random.Next(paths.Length)];
            statusCode = random.Next(100) switch
            {
                < 80 => 200, // Большинство ответов с кодом 200
                < 87 => 201,
                < 92 => 404,
                < 96 => 400,
                < 98 => 401,
                _ => 500
            };
            responseSize = statusCode == 204 ? 0 : random.Next(250, 15000);
        }

        var userAgent = userAgents[random.Next(userAgents.Length)];
        var tz = currentTime.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", "");
        var formattedDate = $"{currentTime.ToString("dd/MMM/yyyy:HH:mm:ss", CultureInfo.InvariantCulture)} {tz}";

        writer.WriteLine($"{ip} - - [{formattedDate}] \"{method} {path} HTTP/1.1\" {statusCode} {responseSize} \"-\" \"{userAgent}\"");
    }

    Console.WriteLine($"Сгенерировано строк: {lineCount}. Файл: {filePath} (seed: {seed})");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка при записи файла «{filePath}»: {ex.Message}");
    return 1;
}
