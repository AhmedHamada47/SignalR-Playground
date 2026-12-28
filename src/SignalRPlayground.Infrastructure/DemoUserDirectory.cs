using SignalRPlayground.Application.Abstractions;

namespace SignalRPlayground.Infrastructure;

/// <summary>
/// DEMO ONLY: a fixed list from appsettings.Development.json, with readable passwords.
/// A real app uses ASP.NET Core Identity (hashed passwords in a database) or an outside login.
/// </summary>
public class DemoUserDirectory(IEnumerable<DemoUser> users) : IUserDirectory
{
    private readonly Dictionary<string, DemoUser> _users = users.ToDictionary(u => u.Name);

    public bool CheckPassword(string name, string password) =>
        _users.TryGetValue(name, out var user) && user.Password == password;

    public bool CanUseRoom(string name, string room) =>
        _users.TryGetValue(name, out var user) && user.Rooms.Contains(room);
}
