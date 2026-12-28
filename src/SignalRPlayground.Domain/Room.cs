namespace SignalRPlayground.Domain;

/// <summary>The rules of one game room. Knows nothing about SignalR, HTTP or storage.</summary>
public class Room
{
    private readonly HashSet<string> _members = [];
    private int _secret = NewSecret(); // private: it can never be sent to a client by mistake

    public bool IsEmpty => _members.Count == 0;

    public void Add(string memberId) => _members.Add(memberId);

    public void Remove(string memberId) => _members.Remove(memberId);

    public bool Has(string memberId) => _members.Contains(memberId);

    public string? OpponentOf(string memberId) => _members.FirstOrDefault(id => id != memberId);

    public void StartRound() => _secret = NewSecret();

    public GuessResult Guess(int number) =>
        number == _secret ? GuessResult.Correct
        : number < _secret ? GuessResult.Higher
        : GuessResult.Lower;

    private static int NewSecret() => Random.Shared.Next(1, 101);
}
