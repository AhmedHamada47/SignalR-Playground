using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Application;

/// <summary>What a player can do in a room.</summary>
public class GameService(IRoomStore rooms, IUserDirectory users)
{
    public void CheckAccess(string userName, string room)
    {
        if (!users.CanUseRoom(userName, room))
            throw new AccessDeniedException();
    }

    public void Join(string room, string memberId) => rooms.Join(room, memberId);

    public void Leave(string room, string memberId) => rooms.Leave(room, memberId);

    public string? FindOpponent(string room, string memberId) => rooms.FindOpponent(room, memberId);

    public GuessResult Guess(string room, string memberId, int number) =>
        rooms.Guess(room, memberId, number) ?? throw new GameRuleException("Join a room first.");

    public bool TryStartRound(string room, string memberId) => rooms.TryStartRound(room, memberId);
}
