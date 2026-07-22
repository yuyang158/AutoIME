using AutoIME.Models;
using AutoIME.Native;

namespace AutoIME.Services;

public sealed class ForegroundWatcher : IDisposable
{
    private readonly WindowInspector _inspector;
    private NativeMethods.WinEventDelegate? _callback;
    private IntPtr _hook;
    private IntPtr _lastHwnd;
    private bool _disposed;

    public event EventHandler<WindowInfo>? ForegroundChanged;

    public ForegroundWatcher(WindowInspector inspector)
    {
        _inspector = inspector;
    }

    public void Start()
    {
        if (_hook != IntPtr.Zero)
            return;

        // Keep delegate alive for the lifetime of the hook.
        _callback = OnWinEvent;
        _hook = NativeMethods.SetWinEventHook(
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero,
            _callback,
            0,
            0,
            NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);

        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("Failed to install foreground window hook.");

        // Emit current foreground once.
        EmitCurrent();
    }

    public void Stop()
    {
        if (_hook == IntPtr.Zero)
            return;

        NativeMethods.UnhookWinEvent(_hook);
        _hook = IntPtr.Zero;
        _callback = null;
    }

    public void EmitCurrent()
    {
        var info = _inspector.GetForegroundWindowInfo();
        if (info is null)
            return;

        _lastHwnd = info.Hwnd;
        ForegroundChanged?.Invoke(this, info);
    }

    private void OnWinEvent(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        if (eventType != NativeMethods.EVENT_SYSTEM_FOREGROUND || hwnd == IntPtr.Zero)
            return;

        if (hwnd == _lastHwnd)
            return;

        // Defer slightly so title/process info settle after focus change.
        var captured = hwnd;
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var info = _inspector.Inspect(captured);
                if (info is null)
                    return;

                if (info.Hwnd == _lastHwnd)
                    return;

                _lastHwnd = info.Hwnd;
                ForegroundChanged?.Invoke(this, info);
            }
            catch
            {
                // Never crash the process from a win-event callback.
            }
        });
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        Stop();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
