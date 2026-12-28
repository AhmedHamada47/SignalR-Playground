using System.Security.Claims;
using SignalRPlayground.Application;

namespace SignalRPlayground.Api.Endpoints;

/// <summary>Loading is normal HTTP. SignalR only brings what is new.</summary>
public static class MessagesEndpoint
{
    public static async Task<IResult> HandleAsync(string room, long? after, ClaimsPrincipal user, ChatService chat)
    {
        try
        {
            var name = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            return Results.Ok(await chat.GetHistoryAsync(name, room, after));
        }
        catch (AccessDeniedException)
        {
            return Results.Forbid();
        }
    }
}
