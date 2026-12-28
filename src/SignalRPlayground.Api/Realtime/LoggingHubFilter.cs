using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;

namespace SignalRPlayground.Api.Realtime;

/// <summary>Like middleware, but around each hub method. Good for logging, timing and validation.</summary>
public class LoggingHubFilter(ILogger<LoggingHubFilter> logger) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext context,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            return await next(context);
        }
        finally
        {
            // Log the method, never the message text: chat is private.
            logger.LogInformation("{Method} took {Elapsed} ms",
                context.HubMethodName, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }
}
