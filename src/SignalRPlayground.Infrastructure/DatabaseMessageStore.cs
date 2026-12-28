using Microsoft.EntityFrameworkCore;
using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Infrastructure;

public class DatabaseMessageStore(ChatDbContext db) : IMessageStore
{
    public async Task SaveAsync(ChatMessage message)
    {
        db.Messages.Add(message);
        await db.SaveChangesAsync(); // fills message.Id
    }

    public async Task<List<ChatMessage>> GetLatestAsync(string room, int count)
    {
        var newestFirst = await db.Messages.AsNoTracking()
            .Where(m => m.Room == room)
            .OrderByDescending(m => m.Id)
            .Take(count)
            .ToListAsync();

        newestFirst.Reverse();
        return newestFirst;
    }

    public Task<List<ChatMessage>> GetAfterAsync(string room, long afterId, int count) =>
        db.Messages.AsNoTracking()
            .Where(m => m.Room == room && m.Id > afterId)
            .OrderBy(m => m.Id)
            .Take(count)
            .ToListAsync();
}
