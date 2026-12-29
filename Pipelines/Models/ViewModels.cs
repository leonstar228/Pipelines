using Pipelines.Dtos;

namespace Pipelines.Models;

public record IncidentIndex(IncidentFilterDto Filter, List<IncidentListDto> Items,
    IReadOnlyList<string> Employees, Dictionary<string, int> Counts, int Total, int PageCount);
public record DetailsPage(IncidentDetailsDto Incident, IReadOnlyList<string> Employees);
public record EmployeeStats(string Name, int Total, int Active, int Closed);
public record RequestEntry(DateTimeOffset Time, string Method, string Path, int StatusCode, double ElapsedMs);
