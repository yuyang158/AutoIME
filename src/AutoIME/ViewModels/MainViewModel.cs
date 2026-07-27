using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using AutoIME.Models;
using AutoIME.Services;

namespace AutoIME.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ConfigStore _configStore;
    private readonly AutostartService _autostartService;
    private readonly ImeSwitcher _imeSwitcher;
    private readonly WindowInspector _windowInspector;
    private readonly RuleEngine _ruleEngine;
    private readonly AutoSwitchService _autoSwitch;
    private readonly AppLogger _logger;

    private SwitchRule? _selectedRule;
    private string _statusText = "Ready";
    private string _testResult = string.Empty;
    private bool _paused;
    private bool _startWithWindows;
    private bool _enableLogging;
    private FallbackMode _fallbackMode = FallbackMode.DoNothing;
    private InstalledIme? _defaultIme;
    private AccentOption _selectedAccent = AccentService.Resolve(AccentService.DefaultAccentName);
    private RuleEditorViewModel _editor;
    private bool _loading;

    public MainViewModel(
        ConfigStore configStore,
        AutostartService autostartService,
        ImeSwitcher imeSwitcher,
        WindowInspector windowInspector,
        RuleEngine ruleEngine,
        AutoSwitchService autoSwitch,
        AppLogger logger)
    {
        _configStore = configStore;
        _autostartService = autostartService;
        _imeSwitcher = imeSwitcher;
        _windowInspector = windowInspector;
        _ruleEngine = ruleEngine;
        _autoSwitch = autoSwitch;
        _logger = logger;
        _editor = new RuleEditorViewModel();

        Rules = new ObservableCollection<SwitchRule>();
        InstalledImes = new ObservableCollection<InstalledIme>();
        AccentOptions = AccentOption.All;
        FallbackModes = Enum.GetValues<FallbackMode>();
        MatchOperators = Enum.GetValues<MatchOperator>();

        AddRuleCommand = new RelayCommand(AddRule);
        DeleteRuleCommand = new RelayCommand(DeleteSelectedRule, () => SelectedRule is not null);
        SaveCommand = new RelayCommand(SaveAll);
        CaptureWindowCommand = new RelayCommand(CaptureCurrentWindow);
        TestMatchCommand = new RelayCommand(TestMatch);
        MoveUpCommand = new RelayCommand(() => MoveSelected(-1), () => CanMove(-1));
        MoveDownCommand = new RelayCommand(() => MoveSelected(1), () => CanMove(1));
        ApplyEditorCommand = new RelayCommand(ApplyEditorToSelected, () => SelectedRule is not null);
        OpenLogCommand = new RelayCommand(OpenLogFolder);
        RefreshImesCommand = new RelayCommand(RefreshImes);

        _autoSwitch.StatusChanged += (_, msg) =>
            Application.Current.Dispatcher.Invoke(() => StatusText = msg);

        LoadFromConfig(_autoSwitch.Config);
    }

    public ObservableCollection<SwitchRule> Rules { get; }
    public ObservableCollection<InstalledIme> InstalledImes { get; }
    public AccentOption[] AccentOptions { get; }
    public FallbackMode[] FallbackModes { get; }
    public MatchOperator[] MatchOperators { get; }

    public RuleEditorViewModel Editor
    {
        get => _editor;
        private set => SetProperty(ref _editor, value);
    }

    public SwitchRule? SelectedRule
    {
        get => _selectedRule;
        set
        {
            if (!SetProperty(ref _selectedRule, value))
                return;

            if (value is not null)
                Editor.Load(value, InstalledImes.ToList());
            else
                Editor = new RuleEditorViewModel();
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public string TestResult
    {
        get => _testResult;
        set => SetProperty(ref _testResult, value);
    }

    public bool Paused
    {
        get => _paused;
        set
        {
            if (!SetProperty(ref _paused, value))
                return;

            if (_loading)
                return;

            var config = _autoSwitch.Config;
            config.Paused = value;
            _autoSwitch.UpdateConfig(config);
            try { _configStore.Save(config); } catch { /* ignore */ }
            StatusText = value ? "Paused" : "Watching";
        }
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => SetProperty(ref _startWithWindows, value);
    }

    public bool EnableLogging
    {
        get => _enableLogging;
        set
        {
            if (!SetProperty(ref _enableLogging, value))
                return;

            if (_loading)
                return;

            var config = _autoSwitch.Config;
            config.EnableLogging = value;
            _autoSwitch.UpdateConfig(config);
        }
    }

    public FallbackMode FallbackMode
    {
        get => _fallbackMode;
        set => SetProperty(ref _fallbackMode, value);
    }

    public InstalledIme? DefaultIme
    {
        get => _defaultIme;
        set => SetProperty(ref _defaultIme, value);
    }

    public AccentOption SelectedAccent
    {
        get => _selectedAccent;
        set
        {
            if (value is null)
                return;

            if (!SetProperty(ref _selectedAccent, value))
            {
                // Re-apply when the same swatch is clicked again after theme resources drift.
                AccentService.Apply(value.Name);
                return;
            }

            AccentService.Apply(value.Name);

            if (_loading)
                return;

            var config = _autoSwitch.Config;
            config.AccentColor = value.Name;
            try { _configStore.Save(config); } catch { /* ignore */ }
        }
    }

    public ICommand AddRuleCommand { get; }
    public ICommand DeleteRuleCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CaptureWindowCommand { get; }
    public ICommand TestMatchCommand { get; }
    public ICommand MoveUpCommand { get; }
    public ICommand MoveDownCommand { get; }
    public ICommand ApplyEditorCommand { get; }
    public ICommand OpenLogCommand { get; }
    public ICommand RefreshImesCommand { get; }

    public AppConfig BuildConfig()
    {
        // Persist any in-progress editor edits for the selected rule.
        if (SelectedRule is not null)
            ApplyEditorToSelected();

        RecomputePrioritiesFromOrder();

        return new AppConfig
        {
            Paused = Paused,
            StartWithWindows = StartWithWindows,
            EnableLogging = EnableLogging,
            AccentColor = SelectedAccent.Name,
            FallbackMode = FallbackMode,
            DefaultIme = DefaultIme is null
                ? null
                : new ImeTarget { Hkl = DefaultIme.Hkl, DisplayName = DefaultIme.DisplayName },
            Rules = Rules.Select(CloneRule).ToList()
        };
    }

    public void SetPausedFromExternal(bool paused)
    {
        if (_paused == paused)
            return;

        _paused = paused;
        OnPropertyChanged(nameof(Paused));
        StatusText = paused ? "Paused" : "Watching";
    }

    public void SaveAll()
    {
        var config = BuildConfig();
        try
        {
            _autostartService.SetEnabled(config.StartWithWindows);
        }
        catch (Exception ex)
        {
            StatusText = $"Autostart failed: {ex.Message}";
        }

        _configStore.Save(config);
        _autoSwitch.UpdateConfig(config);
        _logger.Info("Configuration saved.");
        StatusText = "Saved";
    }

    private void LoadFromConfig(AppConfig config)
    {
        _loading = true;
        try
        {
            RefreshImes();

            Rules.Clear();
            foreach (var rule in config.Rules.OrderByDescending(r => r.Priority).ThenBy(r => r.Name))
                Rules.Add(CloneRule(rule));

            Paused = config.Paused;
            StartWithWindows = config.StartWithWindows || _autostartService.IsEnabled();
            EnableLogging = config.EnableLogging;
            SelectedAccent = AccentService.Resolve(config.AccentColor);
            FallbackMode = config.FallbackMode;
            DefaultIme = config.DefaultIme is null
                ? null
                : InstalledImes.FirstOrDefault(i =>
                    string.Equals(i.Hkl, config.DefaultIme.Hkl, StringComparison.OrdinalIgnoreCase));

            SelectedRule = Rules.FirstOrDefault();
            StatusText = Paused ? "Paused" : "Watching";
        }
        finally
        {
            _loading = false;
        }
    }

    private void RefreshImes()
    {
        var selectedHkl = SelectedRule?.Ime.Hkl;
        var defaultHkl = DefaultIme?.Hkl;
        var editorHkl = Editor.SelectedIme?.Hkl;

        InstalledImes.Clear();
        foreach (var ime in _imeSwitcher.GetInstalledImes())
            InstalledImes.Add(ime);

        if (defaultHkl is not null)
            DefaultIme = InstalledImes.FirstOrDefault(i =>
                string.Equals(i.Hkl, defaultHkl, StringComparison.OrdinalIgnoreCase));

        if (editorHkl is not null)
            Editor.SelectedIme = InstalledImes.FirstOrDefault(i =>
                string.Equals(i.Hkl, editorHkl, StringComparison.OrdinalIgnoreCase));

        if (selectedHkl is not null && SelectedRule is not null)
        {
            // Keep selection binding stable.
            SelectedRule = Rules.FirstOrDefault(r => r.Id == SelectedRule.Id);
        }
    }

    private void AddRule()
    {
        var rule = new SwitchRule
        {
            Name = "New Rule",
            Priority = Rules.Count == 0 ? 100 : Rules.Max(r => r.Priority) + 10,
            Enabled = true,
            Ime = InstalledImes.FirstOrDefault() is { } ime
                ? new ImeTarget { Hkl = ime.Hkl, DisplayName = ime.DisplayName }
                : new ImeTarget()
        };

        Rules.Insert(0, rule);
        SelectedRule = rule;
        RecomputePrioritiesFromOrder();
    }

    private void DeleteSelectedRule()
    {
        if (SelectedRule is null)
            return;

        var index = Rules.IndexOf(SelectedRule);
        Rules.Remove(SelectedRule);
        SelectedRule = Rules.Count == 0
            ? null
            : Rules[Math.Clamp(index, 0, Rules.Count - 1)];
        RecomputePrioritiesFromOrder();
    }

    private void ApplyEditorToSelected()
    {
        if (SelectedRule is null)
            return;

        var updated = Editor.ToRule();
        var index = Rules.IndexOf(SelectedRule);
        if (index < 0)
            return;

        Rules[index] = updated;
        SelectedRule = updated;
    }

    private void CaptureCurrentWindow()
    {
        // Small delay so the user can Alt-Tab away from settings if desired.
        StatusText = "Capturing foreground window in 1.5s…";
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1500)
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var info = _windowInspector.GetForegroundWindowInfo();
            if (info is null)
            {
                StatusText = "No foreground window.";
                return;
            }

            if (SelectedRule is null)
                AddRule();

            Editor.ApplyCapture(info);
            ApplyEditorToSelected();
            StatusText = $"Captured: {info.Summary}";
        };
        timer.Start();
    }

    private void TestMatch()
    {
        // Delay so user can focus the target window.
        StatusText = "Testing match in 1.5s…";
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1500)
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var snapshot = BuildConfig();
            var info = _windowInspector.GetForegroundWindowInfo();
            if (info is null)
            {
                TestResult = "No foreground window.";
                return;
            }

            var match = _ruleEngine.FindMatch(snapshot, info);
            TestResult = match is null
                ? $"No match for {info.ProcessName} / '{info.WindowTitle}'"
                : $"Matched '{match.Name}' → {match.Ime.DisplayName}\n{info.ProcessName} | {info.WindowClass}\n{info.WindowTitle}";
            StatusText = match is null ? "No match" : $"Matched: {match.Name}";
        };
        timer.Start();
    }

    private bool CanMove(int delta)
    {
        if (SelectedRule is null)
            return false;
        var index = Rules.IndexOf(SelectedRule);
        var target = index + delta;
        return index >= 0 && target >= 0 && target < Rules.Count;
    }

    private void MoveSelected(int delta)
    {
        if (SelectedRule is null)
            return;

        var index = Rules.IndexOf(SelectedRule);
        var target = index + delta;
        if (target < 0 || target >= Rules.Count)
            return;

        Rules.Move(index, target);
        RecomputePrioritiesFromOrder();
        SelectedRule = Rules[target];
    }

    private void RecomputePrioritiesFromOrder()
    {
        // Higher in the list = higher priority.
        var priority = Rules.Count * 10;
        foreach (var rule in Rules)
        {
            rule.Priority = priority;
            priority -= 10;
        }
    }

    private static SwitchRule CloneRule(SwitchRule rule) => new()
    {
        Id = rule.Id,
        Name = rule.Name,
        Priority = rule.Priority,
        Enabled = rule.Enabled,
        Match = new RuleMatch
        {
            ProcessName = CloneCondition(rule.Match.ProcessName),
            ProcessPath = CloneCondition(rule.Match.ProcessPath),
            WindowTitle = CloneCondition(rule.Match.WindowTitle),
            WindowClass = CloneCondition(rule.Match.WindowClass),
            PackageFamilyName = CloneCondition(rule.Match.PackageFamilyName)
        },
        Ime = new ImeTarget
        {
            Hkl = rule.Ime.Hkl,
            DisplayName = rule.Ime.DisplayName
        }
    };

    private static MatchCondition? CloneCondition(MatchCondition? c) =>
        c is null
            ? null
            : new MatchCondition { Op = c.Op, Value = c.Value, IgnoreCase = c.IgnoreCase };

    private void OpenLogFolder()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(_logger.LogPath);
            if (!string.IsNullOrEmpty(dir))
                System.Diagnostics.Process.Start("explorer.exe", dir);
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
        }
    }
}
