using SignalRPlayground.Domain;

namespace SignalRPlayground.Api.Realtime;

/// <summary>
/// Everything the SERVER can call on the CLIENT. The method name is the event name in JavaScript:
/// connection.on("MessageReceived", ...). An interface means no event names as strings on the server.
/// </summary>
public interface IGameClient
{
    Task MessageReceived(string from, string text);
    Task PrivateMessageReceived(string from, string text);
    Task PlayerJoined(string name);
    Task PlayerLeft(string name);
    Task GuessMade(string name, int number, GuessResult result);
    Task RoundStarted(string startedBy);
    Task Announced(string text);
    Task OnlineCountChanged(int count);

    /// <summary>A "client result": the server asks one client a question and waits for the answer.</summary>
    Task<bool> ConfirmNewRound(string askedBy, CancellationToken cancellationToken);
}
