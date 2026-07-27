using System.Windows;
using AutoIME.Services;
using AutoIME.Tray;
using AutoIME.ViewModels;

namespace AutoIME;

public partial class App : Application
{
    private ConfigStore? _configStore;
    private AutoSwitchService? _autoSwitch;
    private TrayIconService? _tray;
    private MainWindow? _mainWindow;
    private Mutex? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(true, "Local\\AutoIME_SingleInstance", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show("AutoIME is already running.", "AutoIME", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "AutoIME Error", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            Bootstrap();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to start AutoIME:\n{ex.Message}", "AutoIME", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void Bootstrap()
    {
        _configStore = new ConfigStore();
        var config = _configStore.Load();

        var logger = new AppLogger();
        var inspector = new WindowInspector();
        var watcher = new ForegroundWatcher(inspector);
        var ruleEngine = new RuleEngine();
        var imeSwitcher = new ImeSwitcher();
        var autostart = new AutostartService();

        // Sync autostart flag with registry reality.
        config.StartWithWindows = autostart.IsEnabled();
        AccentService.Apply(config.AccentColor);

        _autoSwitch = new AutoSwitchService(watcher, ruleEngine, imeSwitcher, logger, config);
        var viewModel = new MainViewModel(
            _configStore,
            autostart,
            imeSwitcher,
            inspector,
            ruleEngine,
            _autoSwitch,
            logger);

        _mainWindow = new MainWindow(viewModel);
        _tray = new TrayIconService(
            _autoSwitch,
            showSettings: () => _mainWindow.ShowSettings(),
            exit: ExitApp);
        _tray.Initialize();

        _autoSwitch.Start();

        // First run: open settings so the user can add rules.
        if (config.Rules.Count == 0)
            _mainWindow.ShowSettings();
    }

    private void ExitApp()
    {
        try
        {
            _tray?.Dispose();
            _autoSwitch?.Dispose();
            _singleInstance?.ReleaseMutex();
            _singleInstance?.Dispose();
        }
        finally
        {
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _autoSwitch?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
