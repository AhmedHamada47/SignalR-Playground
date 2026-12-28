using System.Text.Json.Serialization;

namespace SignalRPlayground.Game;

[JsonConverter(typeof(JsonStringEnumConverter<GuessResult>))] // send "Higher", not 0
public enum GuessResult
{
    Higher,
    Lower,
    Correct
}
