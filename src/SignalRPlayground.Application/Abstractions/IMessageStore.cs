using SignalRPlayground.Domain;

namespace SignalRPlayground.Application.Abstractions;

public interface IMessageStore
{
    Task SaveAsync(ChatMessage message);

    /// <summary>The newest messages of a room, oldest first.</summary>
    Task<List<ChatMessage>> GetLatestAsync(string room, int count);

    /// <summary>The messages that came after one the client already has, oldest first.</summary>
    Task<List<ChatMessage>> GetAfterAsync(string room, long afterId, int count);
}
