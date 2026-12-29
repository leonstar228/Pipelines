namespace Pipelines.Models;

public record Incident
{
    public required int Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Category { get; init; }
    public required string Priority { get; init; }
    public required string ReporterName { get; init; }
    public required string ReporterEmail { get; init; }
    public string Status { get; init; } = "New";
    public string? AssignedTo { get; init; }
    public string? Comment { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public DateTimeOffset? ClosedAt { get; init; }
}

public static class Catalog
{
    public static readonly Dictionary<string, string> Statuses = new()
    {
        ["New"] = "Нові", ["InProgress"] = "У роботі", ["Closed"] = "Закриті"
    };
    public static readonly Dictionary<string, string> Priorities = new()
    {
        ["High"] = "Високий", ["Medium"] = "Середній", ["Low"] = "Низький"
    };
    public static readonly string[] Categories =
        ["Мережа", "Обладнання", "Програмне забезпечення", "Доступ", "Електронна пошта", "Інше"];

    public static string StatusLabel(string status) => status switch
    {
        "New" => "Новий", "Closed" => "Закрито", _ => Statuses[status]
    };
}
