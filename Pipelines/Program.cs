using Microsoft.AspNetCore.Mvc;
using Pipelines.Middleware;
using Pipelines.Services;

namespace Pipelines;

public static class Program
{
    public static void Main(string[] args) => BuildApp(args).Run();

    public static WebApplication BuildApp(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(Program).Assembly.GetName().Name
        });
        builder.Services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        builder.Services.AddSingleton<IncidentService>();
        builder.Services.AddSingleton<RequestLog>();

        var app = builder.Build();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseExceptionHandler("/Home/Error");
        app.UseStaticFiles();
        app.UseRouting();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        return app;
    }
}
