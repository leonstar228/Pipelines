using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Pipelines.Models;

// Exercise real MVC routing, form binding, antiforgery, storage and logs in an isolated directory.
var folder = Directory.CreateTempSubdirectory("pipelines-tests-");
string[] options = ["--contentRoot", folder.FullName, "--urls", "http://127.0.0.1:0",
    "--SeedDemoData", "false", "--Logging:LogLevel:Default", "Error"];
try
{
    await using (var app = Pipelines.Program.BuildApp(options))
    {
        await app.StartAsync();
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            { BaseAddress = new Uri(app.Urls.Single()) };

        async Task<string> Get(string path) => WebUtility.HtmlDecode(await client.GetStringAsync(path));
        var form = await Get("/Home/Create");
        var token = Regex.Match(form, "name=\"__RequestVerificationToken\"[^>]+value=\"([^\"]+)\"").Groups[1].Value;
        Check(token.Length > 0, "Antiforgery token present");

        async Task<string> Post(string action, Dictionary<string,string> values, int expected = 302)
        {
            values["__RequestVerificationToken"] = token;
            using var response = await client.PostAsync("/Home/" + action, new FormUrlEncodedContent(values));
            Check((int)response.StatusCode == expected, $"{action} returned {(int)response.StatusCode}, expected {expected}");
            return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        }

        const string employee = "Ірина Козак";
        const string title = "Перевірка VPN";
        await Post("AddEmployee", new() { ["Name"] = employee });
        Check((await Get("/Home/Employees")).Contains(employee), "Employee listed");
        Check((await Post("Create", new() { ["ReporterEmail"] = "bad" }, 200)).Contains("Перевірте адресу"),
            "Invalid incident rejected");
        await Post("Create", new() {
            ["Title"] = title, ["Category"] = "Мережа", ["Priority"] = "High",
            ["Description"] = "Помилка авторизації", ["ReporterName"] = "Тест",
            ["ReporterEmail"] = "test@example.com"
        });
        Check((await Get("/?Status=New")).Contains(title), "New incident visible");
        await Post("AssignIncident", new() { ["Id"] = "1", ["AssignedTo"] = "Unknown" }, 400);
        await Post("AssignIncident", new() { ["Id"] = "1", ["AssignedTo"] = employee });
        var filters = "/?Search=VPN&Priority=High&Status=InProgress&Category=" + Uri.EscapeDataString("Мережа")
            + "&AssignedTo=" + Uri.EscapeDataString(employee);
        Check((await Get(filters)).Contains(title), "Combined filters include assigned incident");
        Check(!(await Get("/?Priority=Low")).Contains(title), "Priority filter excludes incident");
        await Post("UpdateStatus", new() { ["Id"] = "1", ["Status"] = "InProgress", ["Comment"] = "Уточнення" });
        Check((await Get("/Home/Details/1")).Contains("Уточнення"), "Comment persisted");
        await Post("UpdateStatus", new() { ["Id"] = "1", ["Status"] = "Closed" }, 400);
        await Post("CloseIncident", new() { ["Id"] = "1", ["Comment"] = "  " }, 400);
        await Post("CloseIncident", new() { ["Id"] = "1", ["Comment"] = "Вирішено" });
        await Post("AssignIncident", new() { ["Id"] = "1", ["AssignedTo"] = employee }, 409);
        await Post("CloseIncident", new() { ["Id"] = "999", ["Comment"] = "Тест" }, 404);
        Check((await Get("/?Status=Closed")).Contains(title), "Closed incident listed");
        Check((await Get("/Home/Logs")).Contains("/Home/AssignIncident"), "Log viewer displays assignment");
        await app.StopAsync();
    }

    await using (var restarted = Pipelines.Program.BuildApp(options))
    {
        await restarted.StartAsync();
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false });
        var details = WebUtility.HtmlDecode(await client.GetStringAsync(restarted.Urls.Single() + "/Home/Details/1"));
        Check(details.Contains("Вирішено") && details.Contains("Ірина Козак") && !details.Contains("Призначити виконавця"),
            "Closure and employee survive restart");
        await restarted.StopAsync();
    }

    var entries = Directory.GetFiles(Path.Combine(folder.FullName, "Logs"), "requests-*.log")
        .SelectMany(File.ReadAllLines).Select(line => JsonSerializer.Deserialize<RequestEntry>(line)!).ToList();
    Check(entries.All(e => e.Time != default && e.ElapsedMs >= 0 && !e.Path.Contains('?')), "Request times and paths");
    Check(entries.Any(e => e is { Method: "POST", Path: "/Home/CloseIncident", StatusCode: 302 })
        && entries.Any(e => e.StatusCode == 404), "Successful and failed responses logged");
    Console.WriteLine("All checks passed.");
}
finally
{
    folder.Delete(recursive: true);
}

static void Check(bool passed, string description)
{
    if (!passed) throw new InvalidOperationException(description);
    Console.WriteLine("OK - " + description);
}
