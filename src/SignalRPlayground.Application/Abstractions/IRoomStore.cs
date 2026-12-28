using SignalRPlayground.Domain;

namespace SignalRPlayground.Application.Abstractions;

/// <summary>Where rooms are kept. Every method must be safe when many clients call at the same moment.</summary>
public interface IRoomStore
{
    void Join(string room, string memberId);
    void Leave(string room, string memberId);
    string? FindOpponent(string room, string memberId);

    /// <summary>Null when the player is not in the room.</summary>
    GuessResult? Guess(string room, string memberId, int number);

    /// <summary>False when the player is not in the room any more.</summary>
    bool TryStartRound(string room, string memberId);
}
