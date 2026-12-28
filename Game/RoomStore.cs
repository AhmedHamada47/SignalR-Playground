namespace SignalRPlayground.Game;

/// <summary>
/// All shared state, in memory. Many clients call at the same moment, so every method takes the lock.
/// It never awaits or sends inside the lock. A restart clears it, and a second server would not see it.
/// </summary>
public class RoomStore
{
    private class Room
    {
        public int Secret = NewSecret();
        public readonly HashSet<string> ConnectionIds = [];
    }

    private readonly Lock _lock = new();
    private readonly Dictionary<string, Room> _rooms = [];
    private readonly HashSet<string> _online = [];

    public int OnlineCount
    {
        get { lock (_lock) return _online.Count; }
    }

    public void Connected(string connectionId)
    {
        lock (_lock) _online.Add(connectionId);
    }

    public void Disconnected(string connectionId)
    {
        lock (_lock) _online.Remove(connectionId);
    }

    public void Join(string name, string connectionId)
    {
        lock (_lock)
        {
            if (!_rooms.TryGetValue(name, out var room))
                _rooms[name] = room = new Room();

            room.ConnectionIds.Add(connectionId);
        }
    }

    public void Leave(string name, string connectionId)
    {
        lock (_lock)
        {
            if (!_rooms.TryGetValue(name, out var room))
                return;

            room.ConnectionIds.Remove(connectionId);
            if (room.ConnectionIds.Count == 0)
                _rooms.Remove(name); // otherwise empty rooms would fill the memory
        }
    }

    public GuessResult Guess(string name, int number)
    {
        lock (_lock)
        {
            var secret = _rooms[name].Secret; // stays on the server; clients only get the hint
            return number == secret ? GuessResult.Correct
                : number < secret ? GuessResult.Higher
                : GuessResult.Lower;
        }
    }

    public void StartRound(string name)
    {
        lock (_lock)
        {
            if (_rooms.TryGetValue(name, out var room))
                room.Secret = NewSecret();
        }
    }

    public string? FindOpponent(string name, string connectionId)
    {
        lock (_lock)
            return _rooms.TryGetValue(name, out var room)
                ? room.ConnectionIds.FirstOrDefault(id => id != connectionId)
                : null;
    }

    private static int NewSecret() => Random.Shared.Next(1, 101);
}
