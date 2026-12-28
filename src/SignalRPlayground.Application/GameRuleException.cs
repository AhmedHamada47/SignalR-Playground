namespace SignalRPlayground.Application;

/// <summary>An expected problem. Its message is safe to show to the player.</summary>
public class GameRuleException(string message) : Exception(message);
