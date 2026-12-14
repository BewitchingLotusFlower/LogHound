namespace LogHound.Core;

public record Finding(
    string Ip,
    int Count,
    DateTimeOffset First,
    DateTimeOffset Last
);
