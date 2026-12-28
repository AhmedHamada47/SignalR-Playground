using Microsoft.AspNetCore.SignalR;

namespace SignalRPlayground.Api.Realtime;

/// <summary>
/// Tells SignalR which USER a connection belongs to. Clients.User("Sara") uses this value.
/// DEMO ONLY: anyone can claim any name in the URL. In a real app remove this class and use [Authorize]:
/// SignalR then takes the id from the signed-in user's NameIdentifier claim by itself.
/// </summary>
public class NameUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.GetHttpContext()?.Request.Query["name"].ToString();
}
