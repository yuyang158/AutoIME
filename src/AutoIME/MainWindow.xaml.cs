using System.ComponentModel;
using System.Windows;
using AutoIME.ViewModels;

namespace AutoIME;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Closing += OnClosing;
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // Hide to tray instead of exiting.
        e.Cancel = true;
        Hide();
    }

    public void ShowSettings()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    public void SyncPausedFromTray(bool paused)
    {
        ViewModel.SetPausedFromExternal(paused);
    }
}
