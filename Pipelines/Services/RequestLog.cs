using System.Text.Json;
using Pipelines.Models;

namespace Pipelines.Services;

public class RequestLog(IWebHostEnvironment env)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _directory = Path.Combine(env.ContentRootPath, "Logs");
    private string FileFor(DateTimeOffset time) => Path.Combine(_directory, $"requests-{time:yyyy-MM-dd}.log");

    public async Task AppendAsync(RequestEntry entry)
    {
        await _gate.WaitAsync();
        try
        {
            Directory.CreateDirectory(_directory);
            await File.AppendAllTextAsync(FileFor(entry.Time), JsonSerializer.Serialize(entry) + Environment.NewLine);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<RequestEntry>> ReadTodayAsync()
    {
        var file = FileFor(DateTimeOffset.Now);
        await _gate.WaitAsync();
        try
        {
            if (!File.Exists(file)) return [];
            var entries = new List<RequestEntry>();
            foreach (var line in File.ReadLines(file).TakeLast(100).Reverse())
            {
                try
                {
                    if (JsonSerializer.Deserialize<RequestEntry>(line) is { } entry) entries.Add(entry);
                }
                catch (JsonException) { /* Ignore partial lines after an interrupted write. */ }
            }
            return entries;
        }
        finally
        {
            _gate.Release();
        }
    }
}
