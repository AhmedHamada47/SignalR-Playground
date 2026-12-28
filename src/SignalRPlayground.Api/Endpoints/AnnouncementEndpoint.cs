using SignalRPlayground.Application;

namespace SignalRPlayground.Api.Endpoints;

/// <summary>A normal HTTP request that ends in a push to every connected client.</summary>
public static class AnnouncementEndpoint
{
    public record AnnouncementRequest(string? Text);

    public static async Task<IResult> HandleAsync(AnnouncementRequest request, AnnouncementService announcements)
    {
        try
        {
            await announcements.SendAsync(request.Text);
            return Results.Accepted();
        }
        catch (GameRuleException e)
        {
            return Results.BadRequest(e.Message);
        }
    }
}
