namespace AutoIME.Models;

public sealed class AppConfig
{
    public bool Paused { get; set; }
    public bool StartWithWindows { get; set; }
    public bool EnableLogging { get; set; }
    public string AccentColor { get; set; } = "Blue";
    public FallbackMode FallbackMode { get; set; } = FallbackMode.DoNothing;
    public ImeTarget? DefaultIme { get; set; }
    public List<SwitchRule> Rules { get; set; } = [];
}
