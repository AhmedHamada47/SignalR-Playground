using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Game;

namespace SignalRPlayground.Realtime;

/// <summary>A background job that pushes to clients. Nobody asked; the server speaks first.</summary>
public class OnlineCountService(IHubContext<GameHub, IGameClient> hub, RoomStore rooms) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        var lastCount = 0;

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var count = rooms.OnlineCount;
            if (count == lastCount)
                continue; // send only when something changed

            lastCount = count;
            await hub.Clients.All.OnlineCountChanged(count);
        }
    }
}
