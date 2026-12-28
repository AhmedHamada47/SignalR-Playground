using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Api.Realtime;

/// <summary>The SignalR side of IGameNotifier. IHubContext sends to clients from OUTSIDE the hub.</summary>
public class SignalRGameNotifier(IHubContext<GameHub, IGameClient> hub) : IGameNotifier
{
    public Task AnnounceAsync(string text) => hub.Clients.All.Announced(text);

    public Task OnlineCountChangedAsync(int count) => hub.Clients.All.OnlineCountChanged(count);
}
