using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Infrastructure;

/// <summary>
/// Rooms in memory. Many clients call at the same moment, so every method takes the lock,
/// and nothing awaits or sends inside it. A restart clears it, and a second server would not see it.
/// </summary>
public class InMemoryRoomStore : IRoomStore
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Room> _rooms = [];

    public void Join(string room, string memberId)
    {
        lock (_lock)
        {
            if (!_rooms.TryGetValue(room, out var found))
                _rooms[room] = found = new Room();

            found.Add(memberId);
        }
    }

    public void Leave(string room, string memberId)
    {
        lock (_lock)
        {
            if (!_rooms.TryGetValue(room, out var found))
                return;

            found.Remove(memberId);
            if (found.IsEmpty)
                _rooms.Remove(room); // otherwise empty rooms would fill the memory
        }
    }

    public string? FindOpponent(string room, string memberId)
    {
        lock (_lock)
            return FindFor(room, memberId)?.OpponentOf(memberId);
    }

    public GuessResult? Guess(string room, string memberId, int number)
    {
        lock (_lock)
            return FindFor(room, memberId)?.Guess(number);
    }

    public bool TryStartRound(string room, string memberId)
    {
        lock (_lock)
        {
            var found = FindFor(room, memberId);
            found?.StartRound();
            return found is not null;
        }
    }

    private Room? FindFor(string room, string memberId) =>
        _rooms.TryGetValue(room, out var found) && found.Has(memberId) ? found : null;
}
