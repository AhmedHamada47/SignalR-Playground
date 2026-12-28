namespace SignalRPlayground.Application.Abstractions;

/// <summary>Counts the open connections.</summary>
public interface IOnlineTracker
{
    int Count { get; }
    void Add(string connectionId);
    void Remove(string connectionId);
}
