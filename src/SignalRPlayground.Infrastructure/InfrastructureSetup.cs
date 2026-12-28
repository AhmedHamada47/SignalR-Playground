using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Infrastructure;

public static class InfrastructureSetup
{
    public static void AddInfrastructure(this IServiceCollection services, string connectionString, DemoUser[] users)
    {
        services.AddSingleton<IRoomStore, InMemoryRoomStore>(); // hubs are short-lived, so state lives here
        services.AddSingleton<IOnlineTracker, InMemoryOnlineTracker>();
        services.AddSingleton<IUserDirectory>(new DemoUserDirectory(users));

        services.AddDbContext<ChatDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IMessageStore, DatabaseMessageStore>();
    }

    /// <summary>Creates the file on the first run. A real app uses EF migrations.</summary>
    public static async Task CreateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ChatDbContext>().Database.EnsureCreatedAsync();
    }
}
