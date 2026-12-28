using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Application;

namespace SignalRPlayground.Api.Realtime;

/// <summary>
/// Turns a GameRuleException into a HubException, the only exception whose message always reaches the client.
/// So the inner layers never need to know about SignalR errors.
/// </summary>
public class GameRuleFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext context,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(context);
        }
        catch (GameRuleException e)
        {
            throw new HubException(e.Message);
        }
    }
}
