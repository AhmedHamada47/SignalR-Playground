using System.Collections.Concurrent;
using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Infrastructure;

public class InMemoryOnlineTracker : IOnlineTracker
{
    private readonly ConcurrentDictionary<string, byte> _connections = new();

    public int Count => _connections.Count;

    public void Add(string connectionId) => _connections.TryAdd(connectionId, 0);

    public void Remove(string connectionId) => _connections.TryRemove(connectionId, out _);
}
