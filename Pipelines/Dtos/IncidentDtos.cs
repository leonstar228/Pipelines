using System.ComponentModel.DataAnnotations;

namespace Pipelines.Dtos;

public class CreateIncidentDto
{
    [Required(ErrorMessage = "Введіть назву інциденту.")]
    [StringLength(150, ErrorMessage = "Максимум 150 символів.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Опишіть проблему.")]
    [StringLength(4000, ErrorMessage = "Максимум 4000 символів.")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Виберіть категорію.")]
    public string Category { get; set; } = "";

    [Required(ErrorMessage = "Виберіть пріоритет.")]
    public string Priority { get; set; } = "Low";

    [Required(ErrorMessage = "Введіть ім’я заявника.")]
    [StringLength(100, ErrorMessage = "Максимум 100 символів.")]
    public string ReporterName { get; set; } = "";

    [Required(ErrorMessage = "Введіть пошту заявника.")]
    [EmailAddress(ErrorMessage = "Перевірте адресу електронної пошти.")]
    [StringLength(254, ErrorMessage = "Максимум 254 символи.")]
    public string ReporterEmail { get; set; } = "";
}

public class AssignIncidentDto
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "Виберіть працівника.")]
    [StringLength(100)]
    public string AssignedTo { get; set; } = "";
}

public class CloseIncidentDto
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "Опишіть, як вирішили проблему.")]
    [StringLength(2000, ErrorMessage = "Максимум 2000 символів.")]
    public string Comment { get; set; } = "";
}

public class UpdateStatusDto
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "Виберіть статус.")]
    [RegularExpression("^(New|InProgress)$", ErrorMessage = "Недопустимий статус.")]
    public string Status { get; set; } = "";

    [StringLength(2000, ErrorMessage = "Максимум 2000 символів.")]
    public string? Comment { get; set; }
}

public class IncidentFilterDto
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public string? AssignedTo { get; set; }
    public int Page { get; set; } = 1;
}

public record IncidentListDto(int Id, string Title, string Category, string Priority,
    string Status, string? AssignedTo, string? Comment, DateTimeOffset CreatedAt);

public record IncidentDetailsDto(int Id, string Title, string Description, string Category,
    string Priority, string Status, string ReporterName, string ReporterEmail,
    string? AssignedTo, string? Comment, DateTimeOffset CreatedAt, DateTimeOffset? ClosedAt);

public class EmployeeDto
{
    [Required(ErrorMessage = "Введіть ім’я працівника.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Введіть від 2 до 100 символів.")]
    public string Name { get; set; } = "";
}
