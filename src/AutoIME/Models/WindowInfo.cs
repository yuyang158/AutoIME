namespace AutoIME.Models;

public sealed class WindowInfo
{
    public IntPtr Hwnd { get; init; }
    public uint ProcessId { get; init; }
    public uint ThreadId { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public string ProcessPath { get; init; } = string.Empty;
    public string WindowTitle { get; init; } = string.Empty;
    public string WindowClass { get; init; } = string.Empty;
    public string? PackageFamilyName { get; init; }

    public string Summary =>
        string.IsNullOrWhiteSpace(ProcessName)
            ? WindowTitle
            : $"{ProcessName} — {WindowTitle}";
}
