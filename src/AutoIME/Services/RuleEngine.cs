using System.Text.RegularExpressions;
using AutoIME.Models;

namespace AutoIME.Services;

public sealed class RuleEngine
{
    public SwitchRule? FindMatch(AppConfig config, WindowInfo window)
    {
        foreach (var rule in config.Rules
                     .Where(r => r.Enabled)
                     .OrderByDescending(r => r.Priority)
                     .ThenBy(r => r.Name))
        {
            if (Matches(rule.Match, window))
                return rule;
        }

        return null;
    }

    public ImeTarget? ResolveTarget(AppConfig config, WindowInfo window, out SwitchRule? matchedRule)
    {
        matchedRule = FindMatch(config, window);
        if (matchedRule is not null)
            return matchedRule.Ime;

        return config.FallbackMode == FallbackMode.UseDefaultIme
            ? config.DefaultIme
            : null;
    }

    public static bool Matches(RuleMatch match, WindowInfo window)
    {
        var conditions = new List<(MatchCondition? Condition, string Actual)>
        {
            (match.ProcessName, window.ProcessName),
            (match.ProcessPath, window.ProcessPath),
            (match.WindowTitle, window.WindowTitle),
            (match.WindowClass, window.WindowClass),
            (match.PackageFamilyName, window.PackageFamilyName ?? string.Empty)
        };

        var anyDefined = false;
        foreach (var (condition, actual) in conditions)
        {
            if (condition is null || string.IsNullOrWhiteSpace(condition.Value))
                continue;

            anyDefined = true;
            if (!Evaluate(condition, actual))
                return false;
        }

        // A rule with no conditions never matches.
        return anyDefined;
    }

    private static bool Evaluate(MatchCondition condition, string actual)
    {
        var expected = condition.Value;
        var comparison = condition.IgnoreCase
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return condition.Op switch
        {
            MatchOperator.Equals => string.Equals(actual, expected, comparison),
            MatchOperator.Contains => actual.Contains(expected, comparison),
            MatchOperator.StartsWith => actual.StartsWith(expected, comparison),
            MatchOperator.EndsWith => actual.EndsWith(expected, comparison),
            MatchOperator.Regex => MatchRegex(actual, expected, condition.IgnoreCase),
            _ => false
        };
    }

    private static bool MatchRegex(string actual, string pattern, bool ignoreCase)
    {
        try
        {
            var options = ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None;
            return Regex.IsMatch(actual, pattern, options, TimeSpan.FromMilliseconds(250));
        }
        catch (RegexParseException)
        {
            return false;
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }
}
