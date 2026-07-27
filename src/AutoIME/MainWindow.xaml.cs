using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using AutoIME.Models;
using AutoIME.Services;
using AutoIME.ViewModels;
using Wpf.Ui.Controls;

namespace AutoIME;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Closing += OnClosing;
        Loaded += OnLoaded;
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Re-apply after the visual tree and theme dictionaries are fully ready.
        AccentService.Apply(ViewModel.SelectedAccent.Name);
    }

    private void AccentSwatch_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AccentOption option })
        {
            ViewModel.SelectedAccent = option;
            e.Handled = true;
        }
    }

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
