namespace AutoIME.Models;

public sealed class InstalledIme
{
    public string Hkl { get; init; } = string.Empty;
    public IntPtr Handle { get; init; }
    public string DisplayName { get; init; } = string.Empty;

    public override string ToString() => DisplayName;
}
