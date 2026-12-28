namespace SignalRPlayground.Domain;

public class ChatMessage
{
    public long Id { get; init; } // set by the database; always grows, so "after Id 5" means "newer than 5"
    public required string Room { get; init; }
    public required string From { get; init; }
    public required string Text { get; init; }
    public required DateTimeOffset SentAt { get; init; }
}
