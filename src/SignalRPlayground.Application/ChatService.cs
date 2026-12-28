using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Application;

public class ChatService(IMessageStore messages, IUserDirectory users)
{
    public const int PageSize = 50;

    /// <summary>Saves first. The caller pushes only after this succeeds.</summary>
    public async Task<ChatMessage> SaveAsync(string room, string from, string text)
    {
        var message = new ChatMessage
        {
            Room = room,
            From = from,
            Text = MessageText.Clean(text),
            SentAt = DateTimeOffset.UtcNow
        };

        await messages.SaveAsync(message);
        return message;
    }

    /// <summary>No afterId = the newest messages. With afterId = what this client missed.</summary>
    public Task<List<ChatMessage>> GetHistoryAsync(string userName, string room, long? afterId)
    {
        // Check here too: this is reached by HTTP, so JoinRoom has not checked anything.
        if (!users.CanUseRoom(userName, room))
            throw new AccessDeniedException();

        return afterId is null
            ? messages.GetLatestAsync(room, PageSize)
            : messages.GetAfterAsync(room, afterId.Value, PageSize);
    }
}
