using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Application;

/// <summary>What a player can do in a room.</summary>
public class GameService(IRoomStore rooms)
{
    private const int MaxRoomNameLength = 50;

    public static void CheckRoomName(string room)
    {
        if (string.IsNullOrWhiteSpace(room) || room.Length > MaxRoomNameLength)
            throw new GameRuleException($"Room name must be 1-{MaxRoomNameLength} characters.");
    }

    public void Join(string room, string memberId)
    {
        CheckRoomName(room);
        rooms.Join(room, memberId);
    }

    public void Leave(string room, string memberId) => rooms.Leave(room, memberId);

    public string? FindOpponent(string room, string memberId) => rooms.FindOpponent(room, memberId);

    public GuessResult Guess(string room, string memberId, int number) =>
        rooms.Guess(room, memberId, number) ?? throw new GameRuleException("Join a room first.");

    public bool TryStartRound(string room, string memberId) => rooms.TryStartRound(room, memberId);
}
