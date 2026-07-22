using System.Diagnostics;
using System.Text;
using AutoIME.Models;
using AutoIME.Native;

namespace AutoIME.Services;

public sealed class WindowInspector
{
    public WindowInfo? GetForegroundWindowInfo()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        return hwnd == IntPtr.Zero ? null : Inspect(hwnd);
    }

    public WindowInfo? Inspect(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
            return null;

        var root = NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOT);
        if (root != IntPtr.Zero)
            hwnd = root;

        var threadId = NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0)
            return null;

        var title = GetWindowTitle(hwnd);
        var className = GetWindowClass(hwnd);
        var (processName, processPath) = GetProcessInfo(processId);
        var package = GetPackageFamilyName(processId);

        return new WindowInfo
        {
            Hwnd = hwnd,
            ProcessId = processId,
            ThreadId = threadId,
            ProcessName = processName,
            ProcessPath = processPath,
            WindowTitle = title,
            WindowClass = className,
            PackageFamilyName = package
        };
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        var length = NativeMethods.GetWindowTextLength(hwnd);
        if (length <= 0)
            return string.Empty;

        var sb = new StringBuilder(length + 1);
        NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetWindowClass(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        return NativeMethods.GetClassName(hwnd, sb, sb.Capacity) > 0
            ? sb.ToString()
            : string.Empty;
    }

    private static (string Name, string Path) GetProcessInfo(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById((int)processId);
            var name = process.ProcessName;
            if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                name += ".exe";

            string path = string.Empty;
            try
            {
                path = process.MainModule?.FileName ?? string.Empty;
            }
            catch
            {
                path = QueryProcessImagePath(processId) ?? string.Empty;
            }

            if (string.IsNullOrEmpty(path))
                path = QueryProcessImagePath(processId) ?? string.Empty;

            return (name, path);
        }
        catch
        {
            var path = QueryProcessImagePath(processId) ?? string.Empty;
            var name = string.IsNullOrEmpty(path)
                ? string.Empty
                : System.IO.Path.GetFileName(path);
            return (name, path);
        }
    }

    private static string? QueryProcessImagePath(uint processId)
    {
        var handle = NativeMethods.OpenProcess(
            NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION,
            false,
            processId);
        if (handle == IntPtr.Zero)
            return null;

        try
        {
            var size = 1024;
            var sb = new StringBuilder(size);
            return NativeMethods.QueryFullProcessImageName(handle, 0, sb, ref size)
                ? sb.ToString()
                : null;
        }
        finally
        {
            NativeMethods.CloseHandle(handle);
        }
    }

    private static string? GetPackageFamilyName(uint processId)
    {
        var handle = NativeMethods.OpenProcess(
            NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION,
            false,
            processId);
        if (handle == IntPtr.Zero)
            return null;

        try
        {
            uint length = 0;
            var result = NativeMethods.GetApplicationUserModelId(handle, ref length, null);
            // ERROR_INSUFFICIENT_BUFFER = 122
            if (result != 122 || length == 0)
                return null;

            var sb = new StringBuilder((int)length);
            result = NativeMethods.GetApplicationUserModelId(handle, ref length, sb);
            if (result != 0)
                return null;

            var aumid = sb.ToString();
            var bang = aumid.IndexOf('!');
            return bang > 0 ? aumid[..bang] : aumid;
        }
        catch
        {
            return null;
        }
        finally
        {
            NativeMethods.CloseHandle(handle);
        }
    }
}
