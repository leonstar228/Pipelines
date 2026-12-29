using System.Text.Json;
using Pipelines.Dtos;
using Pipelines.Models;

namespace Pipelines.Services;

public record IncidentData(string[] Employees, Incident[] Incidents);
public enum ChangeResult { Saved, Missing, Closed, UnknownEmployee }

public class IncidentService
{
    private const int PageSize = 8;
    private readonly Lock _gate = new();
    private readonly string _file;
    private volatile IncidentData _data;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public IncidentService(IWebHostEnvironment env, IConfiguration config)
    {
        var directory = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(directory);
        _file = Path.Combine(directory, "incidents.json");
        if (File.Exists(_file))
        {
            _data = JsonSerializer.Deserialize<IncidentData>(File.ReadAllText(_file))
                ?? throw new InvalidDataException("Не вдалося прочитати дані інцидентів.");
        }
        else
        {
            _data = config.GetValue<bool>("SeedDemoData") ? DemoData.Create() : new([], []);
            Save(_data);
        }
    }

    // Publish the new snapshot only after replacing the file successfully.
    private void Save(IncidentData next)
    {
        var temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(next, JsonOptions));
        File.Move(temp, _file, overwrite: true);
        _data = next;
    }

    public int CreateIncident(CreateIncidentDto dto)
    {
        lock (_gate)
        {
            var incident = new Incident
            {
                Id = _data.Incidents.Select(i => i.Id).DefaultIfEmpty().Max() + 1,
                Title = dto.Title.Trim(), Description = dto.Description.Trim(),
                Category = dto.Category, Priority = dto.Priority,
                ReporterName = dto.ReporterName.Trim(), ReporterEmail = dto.ReporterEmail.Trim()
            };
            Save(_data with { Incidents = [incident, .. _data.Incidents] });
            return incident.Id;
        }
    }

    public IncidentIndex GetAll(IncidentFilterDto filter)
    {
        var data = _data;
        var query = data.Incidents.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            bool Matches(string text) => text.Contains(term, StringComparison.OrdinalIgnoreCase);
            int.TryParse(term.TrimStart('#'), out var id);
            query = query.Where(i => i.Id == id || Matches(i.Title) || Matches(i.Description)
                || Matches(i.ReporterName) || Matches(i.ReporterEmail));
        }
        if (filter.Priority != null) query = query.Where(i => i.Priority == filter.Priority);
        if (filter.Category != null) query = query.Where(i => i.Category == filter.Category);
        if (filter.AssignedTo == "—") query = query.Where(i => i.AssignedTo == null);
        else if (filter.AssignedTo != null) query = query.Where(i => i.AssignedTo == filter.AssignedTo);

        var matches = query.OrderByDescending(i => i.CreatedAt).ToList();
        var counts = Catalog.Statuses.Keys.ToDictionary(s => s, s => matches.Count(i => i.Status == s));
        counts["All"] = matches.Count;
        if (filter.Status != null) matches.RemoveAll(i => i.Status != filter.Status);
        var pages = Math.Max(1, (matches.Count + PageSize - 1) / PageSize);
        filter.Page = Math.Clamp(filter.Page, 1, pages);
        var items = matches.Skip((filter.Page - 1) * PageSize).Take(PageSize)
            .Select(i => new IncidentListDto(i.Id, i.Title, i.Category, i.Priority,
                i.Status, i.AssignedTo, i.Comment, i.CreatedAt)).ToList();
        return new(filter, items, data.Employees, counts, matches.Count, pages);
    }

    public IncidentDetailsDto? GetDetails(int id)
    {
        var i = _data.Incidents.FirstOrDefault(i => i.Id == id);
        return i == null ? null : new(i.Id, i.Title, i.Description, i.Category, i.Priority,
            i.Status, i.ReporterName, i.ReporterEmail, i.AssignedTo, i.Comment, i.CreatedAt, i.ClosedAt);
    }

    public IReadOnlyList<string> Employees => Array.AsReadOnly(_data.Employees);

    public List<EmployeeStats> GetEmployees()
    {
        var data = _data;
        return data.Employees.Select(name =>
        {
            var assigned = data.Incidents.Where(i => i.AssignedTo == name).ToList();
            var closed = assigned.Count(i => i.Status == "Closed");
            return new EmployeeStats(name, assigned.Count, assigned.Count - closed, closed);
        }).ToList();
    }

    public bool AddEmployee(string name)
    {
        lock (_gate)
        {
            name = name.Trim();
            if (name.Length < 2 || _data.Employees.Contains(name, StringComparer.OrdinalIgnoreCase))
                return false;
            Save(_data with { Employees = [.. _data.Employees, name] });
            return true;
        }
    }

    public ChangeResult AssignIncident(AssignIncidentDto dto) =>
        Change(dto.Id, i => _data.Employees.Contains(dto.AssignedTo)
            ? i with { AssignedTo = dto.AssignedTo, Status = "InProgress" } : null);

    public ChangeResult UpdateIncident(UpdateStatusDto dto) =>
        Change(dto.Id, i => i with { Status = dto.Status, Comment = dto.Comment?.Trim() ?? i.Comment });

    public ChangeResult CloseIncident(CloseIncidentDto dto) =>
        Change(dto.Id, i => i with { Status = "Closed", Comment = dto.Comment.Trim(), ClosedAt = DateTimeOffset.Now });

    private ChangeResult Change(int id, Func<Incident, Incident?> update)
    {
        lock (_gate)
        {
            var index = Array.FindIndex(_data.Incidents, i => i.Id == id);
            if (index < 0) return ChangeResult.Missing;
            var current = _data.Incidents[index];
            if (current.Status == "Closed") return ChangeResult.Closed;
            var updated = update(current);
            if (updated == null) return ChangeResult.UnknownEmployee;
            var incidents = _data.Incidents.ToArray();
            incidents[index] = updated;
            Save(_data with { Incidents = incidents });
            return ChangeResult.Saved;
        }
    }
}
