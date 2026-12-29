using System.Diagnostics;
using Pipelines.Models;
using Pipelines.Services;

namespace Pipelines.Middleware;

public class RequestLoggingMiddleware(RequestDelegate next, RequestLog log, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var started = DateTimeOffset.Now;
        var timer = Stopwatch.GetTimestamp();
        var method = context.Request.Method;
        var path = context.Request.PathBase + context.Request.Path;
        var status = StatusCodes.Status500InternalServerError;
        try
        {
            await next(context);
            status = context.Response.StatusCode;
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(timer).TotalMilliseconds;
            try
            {
                await log.AppendAsync(new RequestEntry(started, method, path, status, Math.Round(elapsed, 2)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogError(ex, "Не вдалося записати HTTP-запит у файл.");
            }
        }
    }
}
