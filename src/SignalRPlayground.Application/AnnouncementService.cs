using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Application;

/// <summary>A normal service that pushes to clients without knowing that SignalR exists.</summary>
public class AnnouncementService(IGameNotifier notifier)
{
    public Task SendAsync(string? text)
    {
        var clean = MessageText.Clean(text);

        // In a real app: save to the database here, and push only after the save succeeds.
        return notifier.AnnounceAsync(clean);
    }
}
