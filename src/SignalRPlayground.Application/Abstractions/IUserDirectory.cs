namespace SignalRPlayground.Application.Abstractions;

/// <summary>Who may log in, and which rooms they may use.</summary>
public interface IUserDirectory
{
    bool CheckPassword(string name, string password);
    bool CanUseRoom(string name, string room);
}
