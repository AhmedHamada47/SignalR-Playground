namespace SignalRPlayground.Application;

/// <summary>One rule for every text that is sent to other people.</summary>
public static class MessageText
{
    private const int MaxLength = 500;

    public static string Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) || text.Length > MaxLength
            ? throw new GameRuleException($"Text must be 1-{MaxLength} characters.")
            : text.Trim();
}
