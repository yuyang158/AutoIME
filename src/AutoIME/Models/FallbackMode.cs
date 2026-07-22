using System.Text.Json.Serialization;

namespace AutoIME.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FallbackMode
{
    /// <summary>Do nothing when no rule matches.</summary>
    DoNothing,

    /// <summary>Switch to the configured default IME.</summary>
    UseDefaultIme
}
