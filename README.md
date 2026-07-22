## AutoIME

Windows tray app that automatically switches the keyboard / IME when you change the foreground window.

### Requirements

- Windows 10/11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (or build self-contained)

### Build & run

```powershell
dotnet build src\AutoIME\AutoIME.csproj -c Release
dotnet run --project src\AutoIME\AutoIME.csproj -c Release
```

Output: `src\AutoIME\bin\Release\net8.0-windows\AutoIME.exe`

### Usage

1. Start AutoIME — it runs in the system tray.
2. Open **Settings** (double-click tray icon or first-run window).
3. Click **Add**, then **Capture current window (1.5s)** and focus the target app.
4. Pick the target IME, adjust match conditions, click **Apply to selected rule**, then **Save**.
5. Use **↑ / ↓** to set priority (top rule wins). Conditions on one rule are AND-combined.

### Match fields

| Field | Example |
|-------|---------|
| Process name | `Code.exe`, `WeChat.exe` |
| Process path | Full path when the same exe name exists twice |
| Window title | Equals / Contains / StartsWith / EndsWith / Regex |
| Window class | e.g. `Chrome_WidgetWin_1` |
| Package family name | UWP / Store apps when available |

### Config

Stored at `%AppData%\AutoIME\config.json`. Optional log: `%AppData%\AutoIME\autoime.log`.

### Tray menu

- **Settings…** — open the rule editor
- **Pause auto-switch** — temporarily disable switching
- **Exit** — quit the app (closing the settings window only hides it)

### Known limitations

- Elevated (Administrator) windows may refuse layout changes unless AutoIME is also elevated.
- Some UWP / game / exclusive-fullscreen apps ignore `WM_INPUTLANGCHANGEREQUEST`.
- Switching is per **window**, not per text box inside the same window.
- Third-party IME internal modes (e.g. Chinese vs English within one IME) are not controlled — only the installed keyboard layout / IME entry is selected.
