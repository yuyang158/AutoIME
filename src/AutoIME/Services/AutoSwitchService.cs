using AutoIME.Models;

namespace AutoIME.Services;

public sealed class AutoSwitchService : IDisposable
{
    private readonly ForegroundWatcher _watcher;
    private readonly RuleEngine _ruleEngine;
    private readonly ImeSwitcher _imeSwitcher;
    private readonly AppLogger _logger;
    private AppConfig _config;
    private bool _disposed;

    public event EventHandler<string>? StatusChanged;

    public AutoSwitchService(
        ForegroundWatcher watcher,
        RuleEngine ruleEngine,
        ImeSwitcher imeSwitcher,
        AppLogger logger,
        AppConfig config)
    {
        _watcher = watcher;
        _ruleEngine = ruleEngine;
        _imeSwitcher = imeSwitcher;
        _logger = logger;
        _config = config;
        _watcher.ForegroundChanged += OnForegroundChanged;
    }

    public AppConfig Config => _config;

    public void UpdateConfig(AppConfig config)
    {
        _config = config;
        _logger.SetEnabled(config.EnableLogging);
    }

    public void Start()
    {
        _logger.SetEnabled(_config.EnableLogging);
        _watcher.Start();
        StatusChanged?.Invoke(this, _config.Paused ? "Paused" : "Watching");
    }

    public SwitchRule? TestCurrentWindow(out WindowInfo? window)
    {
        window = new WindowInspector().GetForegroundWindowInfo();
        return window is null ? null : _ruleEngine.FindMatch(_config, window);
    }

    public SwitchRule? TestWindow(WindowInfo window) => _ruleEngine.FindMatch(_config, window);

    private void OnForegroundChanged(object? sender, WindowInfo window)
    {
        if (_config.Paused)
        {
            _logger.Info($"Paused; ignored {window.ProcessName}");
            return;
        }

        // Skip our own settings window to avoid fighting the user while editing.
        if (string.Equals(window.ProcessName, "AutoIME.exe", StringComparison.OrdinalIgnoreCase))
            return;

        var target = _ruleEngine.ResolveTarget(_config, window, out var rule);
        if (target is null || string.IsNullOrWhiteSpace(target.Hkl))
        {
            _logger.Info($"No rule for {window.ProcessName} / '{window.WindowTitle}'");
            return;
        }

        var ruleName = rule?.Name ?? "(default)";
        if (_imeSwitcher.TrySwitch(window, target, out var error))
        {
            var msg = $"Switched to {target.DisplayName} via '{ruleName}' for {window.ProcessName}";
            _logger.Info(msg);
            StatusChanged?.Invoke(this, msg);
        }
        else
        {
            var msg = error ?? "Switch failed";
            _logger.Warn($"{msg} (rule '{ruleName}', window {window.ProcessName})");
            StatusChanged?.Invoke(this, msg);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _watcher.ForegroundChanged -= OnForegroundChanged;
        _watcher.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
