using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hardcodet.Wpf.TaskbarNotification;
using AutoIME.Services;

namespace AutoIME.Tray;

public sealed class TrayIconService : IDisposable
{
    private readonly AutoSwitchService _autoSwitch;
    private readonly Action _showSettings;
    private readonly Action _exit;
    private TaskbarIcon? _tray;
    private bool _disposed;

    public TrayIconService(AutoSwitchService autoSwitch, Action showSettings, Action exit)
    {
        _autoSwitch = autoSwitch;
        _showSettings = showSettings;
        _exit = exit;
    }

    public void Initialize()
    {
        _tray = new TaskbarIcon
        {
            ToolTipText = "AutoIME",
            IconSource = CreateIcon(),
            ContextMenu = BuildMenu(),
            Visibility = Visibility.Visible
        };

        _tray.TrayMouseDoubleClick += (_, _) => _showSettings();
        _autoSwitch.StatusChanged += OnStatusChanged;
    }

    public void ShowBalloon(string title, string text)
    {
        _tray?.ShowBalloonTip(title, text, BalloonIcon.Info);
    }

    private void OnStatusChanged(object? sender, string e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_tray is not null)
                _tray.ToolTipText = $"AutoIME — {e}";
        });
    }

    private ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();

        var settings = new MenuItem { Header = "Settings…" };
        settings.Click += (_, _) => _showSettings();
        menu.Items.Add(settings);

        var pause = new MenuItem { Header = "Pause auto-switch", IsCheckable = true };
        pause.Click += (_, _) =>
        {
            var config = _autoSwitch.Config;
            config.Paused = pause.IsChecked;
            _autoSwitch.UpdateConfig(config);
            new ConfigStore().Save(config);
            Application.Current.Windows.OfType<MainWindow>().FirstOrDefault()?.SyncPausedFromTray(pause.IsChecked);
        };
        menu.Opened += (_, _) => pause.IsChecked = _autoSwitch.Config.Paused;
        menu.Items.Add(pause);

        menu.Items.Add(new Separator());

        var exit = new MenuItem { Header = "Exit" };
        exit.Click += (_, _) => _exit();
        menu.Items.Add(exit);

        return menu;
    }

    private static ImageSource CreateIcon()
    {
        var uri = new Uri("pack://application:,,,/Assets/app-icon.png", UriKind.Absolute);
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = uri;
        image.DecodePixelWidth = 64;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _autoSwitch.StatusChanged -= OnStatusChanged;
        if (_tray is not null)
        {
            _tray.Dispose();
            _tray = null;
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
