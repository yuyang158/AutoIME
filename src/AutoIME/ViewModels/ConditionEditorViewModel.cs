using AutoIME.Models;

namespace AutoIME.ViewModels;

public sealed class ConditionEditorViewModel : ObservableObject
{
    private bool _enabled;
    private MatchOperator _op = MatchOperator.Equals;
    private string _value = string.Empty;
    private bool _ignoreCase = true;

    public string Label { get; }

    public ConditionEditorViewModel(string label)
    {
        Label = label;
    }

    public bool Enabled
    {
        get => _enabled;
        set => SetProperty(ref _enabled, value);
    }

    public MatchOperator Op
    {
        get => _op;
        set => SetProperty(ref _op, value);
    }

    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    public bool IgnoreCase
    {
        get => _ignoreCase;
        set => SetProperty(ref _ignoreCase, value);
    }

    public void Load(MatchCondition? condition)
    {
        if (condition is null || string.IsNullOrWhiteSpace(condition.Value))
        {
            Enabled = false;
            Op = MatchOperator.Equals;
            Value = string.Empty;
            IgnoreCase = true;
            return;
        }

        Enabled = true;
        Op = condition.Op;
        Value = condition.Value;
        IgnoreCase = condition.IgnoreCase;
    }

    public MatchCondition? ToCondition()
    {
        if (!Enabled || string.IsNullOrWhiteSpace(Value))
            return null;

        return new MatchCondition
        {
            Op = Op,
            Value = Value.Trim(),
            IgnoreCase = IgnoreCase
        };
    }
}
