namespace AutoIME.Models;

public sealed class MatchCondition
{
    public MatchOperator Op { get; set; } = MatchOperator.Equals;
    public string Value { get; set; } = string.Empty;
    public bool IgnoreCase { get; set; } = true;
}
