using System.Globalization;
using System.Text;
using AutoIME.Models;
using AutoIME.Native;

namespace AutoIME.Services;

public sealed class ImeSwitcher
{
    public IReadOnlyList<InstalledIme> GetInstalledImes()
    {
        var count = (int)NativeMethods.GetKeyboardLayoutList(0, null);
        if (count <= 0)
            return [];

        var handles = new IntPtr[count];
        NativeMethods.GetKeyboardLayoutList(count, handles);

        var current = NativeMethods.GetKeyboardLayout(0);
        var list = new List<InstalledIme>(count);

        foreach (var hkl in handles.Distinct())
        {
            var id = FormatHkl(hkl);
            var name = ResolveDisplayName(hkl, id);
            list.Add(new InstalledIme
            {
                Hkl = id,
                Handle = hkl,
                DisplayName = name
            });
        }

        return list
            .OrderByDescending(i => i.Handle == current)
            .ThenBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public InstalledIme? GetCurrentIme(uint threadId = 0)
    {
        var hkl = NativeMethods.GetKeyboardLayout(threadId);
        if (hkl == IntPtr.Zero)
            return null;

        var id = FormatHkl(hkl);
        return new InstalledIme
        {
            Hkl = id,
            Handle = hkl,
            DisplayName = ResolveDisplayName(hkl, id)
        };
    }

    public bool TrySwitch(WindowInfo window, ImeTarget target, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(target.Hkl))
        {
            error = "Target IME HKL is empty.";
            return false;
        }

        var installed = GetInstalledImes();
        var match = ResolveInstalled(installed, target.Hkl, target.DisplayName);
        var hkl = match?.Handle ?? IntPtr.Zero;

        if (hkl == IntPtr.Zero)
        {
            // Last resort: treat stored value as a KLID for LoadKeyboardLayout.
            var klid = ToKlidCandidate(target.Hkl);
            hkl = NativeMethods.LoadKeyboardLayout(klid, NativeMethods.KLF_ACTIVATE);
        }

        if (hkl == IntPtr.Zero)
        {
            error = $"Could not resolve keyboard layout {target.Hkl}.";
            return false;
        }

        var current = NativeMethods.GetKeyboardLayout(window.ThreadId);
        if (LayoutsEqual(current, hkl))
            return true;

        SwitchForWindow(window, hkl);
        return true;
    }

    private static InstalledIme? ResolveInstalled(
        IReadOnlyList<InstalledIme> installed,
        string hkl,
        string displayName)
    {
        var normalized = NormalizeHkl(hkl);
        var exact = installed.FirstOrDefault(i =>
            string.Equals(NormalizeHkl(i.Hkl), normalized, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return exact;

        // Match by language id (low word) when the device id portion changed across sessions.
        if (TryParseHkl(normalized, out var value))
        {
            var langId = (ushort)(value & 0xFFFF);
            var byLang = installed.Where(i =>
            {
                if (!TryParseHkl(i.Hkl, out var v))
                    return false;
                return (ushort)(v & 0xFFFF) == langId;
            }).ToList();

            if (byLang.Count == 1)
                return byLang[0];

            if (byLang.Count > 1 && !string.IsNullOrWhiteSpace(displayName))
            {
                var byName = byLang.FirstOrDefault(i =>
                    string.Equals(i.DisplayName, displayName, StringComparison.OrdinalIgnoreCase)
                    || i.DisplayName.Contains(displayName, StringComparison.OrdinalIgnoreCase)
                    || displayName.Contains(i.DisplayName, StringComparison.OrdinalIgnoreCase));
                if (byName is not null)
                    return byName;
            }
        }

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return installed.FirstOrDefault(i =>
                string.Equals(i.DisplayName, displayName, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    private static void SwitchForWindow(WindowInfo window, IntPtr hkl)
    {
        NativeMethods.PostMessage(
            window.Hwnd,
            NativeMethods.WM_INPUTLANGCHANGEREQUEST,
            (IntPtr)NativeMethods.INPUTLANGCHANGE_SYSCHARSET,
            hkl);

        var currentThread = NativeMethods.GetCurrentThreadId();
        var attached = false;
        try
        {
            if (window.ThreadId != 0 && window.ThreadId != currentThread)
                attached = NativeMethods.AttachThreadInput(currentThread, window.ThreadId, true);

            NativeMethods.ActivateKeyboardLayout(hkl, NativeMethods.KLF_SETFORPROCESS);
        }
        finally
        {
            if (attached)
                NativeMethods.AttachThreadInput(currentThread, window.ThreadId, false);
        }
    }

    public static string FormatHkl(IntPtr hkl)
    {
        var value = unchecked((uint)hkl.ToInt64());
        return value.ToString("X8");
    }

    public static string NormalizeHkl(string hkl)
    {
        var trimmed = hkl.Trim();
        if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            trimmed = trimmed[2..];

        if (trimmed.Length < 8)
            trimmed = trimmed.PadLeft(8, '0');

        return trimmed.ToUpperInvariant();
    }

    private static string ToKlidCandidate(string hkl)
    {
        var normalized = NormalizeHkl(hkl);
        // Prefer low-word language id as 0000XXXX KLID form.
        if (TryParseHkl(normalized, out var value))
        {
            var lang = (ushort)(value & 0xFFFF);
            return lang.ToString("X8");
        }

        return normalized;
    }

    private static bool TryParseHkl(string normalized, out uint value) =>
        uint.TryParse(normalized, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);

    private static bool LayoutsEqual(IntPtr a, IntPtr b) =>
        FormatHkl(a).Equals(FormatHkl(b), StringComparison.OrdinalIgnoreCase);

    private static string ResolveDisplayName(IntPtr hkl, string hklId)
    {
        try
        {
            var sb = new StringBuilder(256);
            if (NativeMethods.ImmGetDescription(hkl, sb, (uint)sb.Capacity) > 0)
            {
                var desc = sb.ToString().Trim();
                if (!string.IsNullOrEmpty(desc))
                    return $"{desc} ({hklId})";
            }
        }
        catch
        {
            // Ignore and fall through.
        }

        try
        {
            var langId = unchecked((ushort)hkl.ToInt64());
            var culture = CultureInfo.GetCultureInfo(langId);
            var name = string.IsNullOrWhiteSpace(culture.DisplayName)
                ? culture.EnglishName
                : culture.DisplayName;
            return $"{name} ({hklId})";
        }
        catch
        {
            return hklId;
        }
    }
}
