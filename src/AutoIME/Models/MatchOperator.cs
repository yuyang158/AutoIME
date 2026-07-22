using System.Text.Json.Serialization;

namespace AutoIME.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MatchOperator
{
    Equals,
    Contains,
    StartsWith,
    EndsWith,
    Regex
}
