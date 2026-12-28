using Microsoft.EntityFrameworkCore;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Infrastructure;

public class ChatDbContext(DbContextOptions<ChatDbContext> options) : DbContext(options)
{
    public DbSet<ChatMessage> Messages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<ChatMessage>().HasIndex(m => new { m.Room, m.Id }); // both queries use it
}
