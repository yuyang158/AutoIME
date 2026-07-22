using System.IO;

namespace AutoIME.Services;

public sealed class AppLogger
{
    private readonly object _sync = new();
    private readonly string _logPath;
    private bool _enabled;

    public AppLogger()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoIME");
        Directory.CreateDirectory(dir);
        _logPath = Path.Combine(dir, "autoime.log");
    }

    public string LogPath => _logPath;

    public void SetEnabled(bool enabled) => _enabled = enabled;

    public void Info(string message) => Write("INFO", message);

    public void Warn(string message) => Write("WARN", message);

    public void Error(string message) => Write("ERROR", message);

    private void Write(string level, string message)
    {
        if (!_enabled)
            return;

        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
            lock (_sync)
            {
                File.AppendAllText(_logPath, line);
            }
        }
        catch
        {
            // Logging must never break the app.
        }
    }
}
