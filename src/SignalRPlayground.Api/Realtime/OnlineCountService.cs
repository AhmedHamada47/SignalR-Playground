using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Api.Realtime;

/// <summary>A background job that pushes to clients. Nobody asked; the server speaks first.</summary>
public class OnlineCountService(IGameNotifier notifier, IOnlineTracker online) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        var lastCount = 0;

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var count = online.Count;
            if (count == lastCount)
                continue; // send only when something changed

            lastCount = count;
            await notifier.OnlineCountChangedAsync(count);
        }
    }
}
