namespace SignalRPlayground.Application.Abstractions;

/// <summary>
/// "Tell the clients". The application only knows this interface, never SignalR.
/// This is how your own services should push in a real project.
/// </summary>
public interface IGameNotifier
{
    Task AnnounceAsync(string text);
    Task OnlineCountChangedAsync(int count);
}
