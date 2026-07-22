namespace AutoIME.Models;

public sealed class RuleMatch
{
    public MatchCondition? ProcessName { get; set; }
    public MatchCondition? ProcessPath { get; set; }
    public MatchCondition? WindowTitle { get; set; }
    public MatchCondition? WindowClass { get; set; }
    public MatchCondition? PackageFamilyName { get; set; }
}
