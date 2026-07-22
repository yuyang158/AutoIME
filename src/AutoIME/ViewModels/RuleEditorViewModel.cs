using AutoIME.Models;

namespace AutoIME.ViewModels;

public sealed class RuleEditorViewModel : ObservableObject
{
    private string _name = "New Rule";
    private int _priority = 100;
    private bool _enabled = true;
    private InstalledIme? _selectedIme;

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public int Priority
    {
        get => _priority;
        set => SetProperty(ref _priority, value);
    }

    public bool Enabled
    {
        get => _enabled;
        set => SetProperty(ref _enabled, value);
    }

    public InstalledIme? SelectedIme
    {
        get => _selectedIme;
        set => SetProperty(ref _selectedIme, value);
    }

    public ConditionEditorViewModel ProcessName { get; } = new("Process name");
    public ConditionEditorViewModel ProcessPath { get; } = new("Process path");
    public ConditionEditorViewModel WindowTitle { get; } = new("Window title");
    public ConditionEditorViewModel WindowClass { get; } = new("Window class");
    public ConditionEditorViewModel PackageFamilyName { get; } = new("Package family name");

    public IEnumerable<ConditionEditorViewModel> Conditions =>
    [
        ProcessName,
        ProcessPath,
        WindowTitle,
        WindowClass,
        PackageFamilyName
    ];

    public void Load(SwitchRule rule, IReadOnlyList<InstalledIme> imes)
    {
        Id = rule.Id;
        Name = rule.Name;
        Priority = rule.Priority;
        Enabled = rule.Enabled;
        ProcessName.Load(rule.Match.ProcessName);
        ProcessPath.Load(rule.Match.ProcessPath);
        WindowTitle.Load(rule.Match.WindowTitle);
        WindowClass.Load(rule.Match.WindowClass);
        PackageFamilyName.Load(rule.Match.PackageFamilyName);

        SelectedIme = imes.FirstOrDefault(i =>
            string.Equals(i.Hkl, rule.Ime.Hkl, StringComparison.OrdinalIgnoreCase))
            ?? imes.FirstOrDefault(i =>
                string.Equals(i.DisplayName, rule.Ime.DisplayName, StringComparison.OrdinalIgnoreCase));
    }

    public void ApplyCapture(WindowInfo info)
    {
        ProcessName.Enabled = !string.IsNullOrWhiteSpace(info.ProcessName);
        ProcessName.Op = MatchOperator.Equals;
        ProcessName.Value = info.ProcessName;

        ProcessPath.Enabled = false;
        ProcessPath.Value = info.ProcessPath;

        WindowTitle.Enabled = !string.IsNullOrWhiteSpace(info.WindowTitle);
        WindowTitle.Op = MatchOperator.Contains;
        WindowTitle.Value = info.WindowTitle;

        WindowClass.Enabled = !string.IsNullOrWhiteSpace(info.WindowClass);
        WindowClass.Op = MatchOperator.Equals;
        WindowClass.Value = info.WindowClass;

        PackageFamilyName.Enabled = !string.IsNullOrWhiteSpace(info.PackageFamilyName);
        PackageFamilyName.Op = MatchOperator.Equals;
        PackageFamilyName.Value = info.PackageFamilyName ?? string.Empty;

        if (string.IsNullOrWhiteSpace(Name) || Name is "New Rule" or "Unnamed Rule")
            Name = string.IsNullOrWhiteSpace(info.ProcessName) ? "Captured Rule" : info.ProcessName;
    }

    public SwitchRule ToRule()
    {
        return new SwitchRule
        {
            Id = Id == Guid.Empty ? Guid.NewGuid() : Id,
            Name = string.IsNullOrWhiteSpace(Name) ? "Unnamed Rule" : Name.Trim(),
            Priority = Priority,
            Enabled = Enabled,
            Match = new RuleMatch
            {
                ProcessName = ProcessName.ToCondition(),
                ProcessPath = ProcessPath.ToCondition(),
                WindowTitle = WindowTitle.ToCondition(),
                WindowClass = WindowClass.ToCondition(),
                PackageFamilyName = PackageFamilyName.ToCondition()
            },
            Ime = new ImeTarget
            {
                Hkl = SelectedIme?.Hkl ?? string.Empty,
                DisplayName = SelectedIme?.DisplayName ?? string.Empty
            }
        };
    }
}
