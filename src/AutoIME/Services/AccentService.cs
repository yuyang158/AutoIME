using System.Windows;
using System.Windows.Media;
using AutoIME.Models;
using Wpf.Ui.Appearance;

namespace AutoIME.Services;

public static class AccentService
{
    public const string DefaultAccentName = "Blue";

    /// <summary>
    /// Theme brushes that bind Color via DynamicResource to accent Color keys.
    /// Those Freezable brushes do not refresh when the Color resource changes, so we
    /// replace the brushes themselves after every accent update.
    /// </summary>
    private static readonly (string BrushKey, string ColorKey)[] DependentBrushes =
    [
        ("SystemAccentColorBrush", "SystemAccentColor"),
        ("SystemAccentBrush", "SystemAccentColor"),
        ("SystemAccentColorPrimaryBrush", "SystemAccentColorPrimary"),
        ("SystemAccentColorSecondaryBrush", "SystemAccentColorSecondary"),
        ("SystemAccentColorTertiaryBrush", "SystemAccentColorTertiary"),
        ("SystemFillColorAttentionBrush", "SystemAccentColorSecondary"),
        ("AccentFillColorDefaultBrush", "AccentFillColorDefault"),
        ("AccentFillColorSecondaryBrush", "AccentFillColorSecondary"),
        ("AccentFillColorTertiaryBrush", "AccentFillColorTertiary"),
        ("AccentFillColorSelectedTextBackgroundBrush", "SystemAccentColor"),
        ("AccentTextFillColorPrimaryBrush", "SystemAccentColorSecondary"),
        ("AccentTextFillColorSecondaryBrush", "SystemAccentColorTertiary"),
        ("AccentTextFillColorTertiaryBrush", "SystemAccentColorPrimary"),
        ("AccentButtonBackground", "AccentFillColorDefault"),
        ("AccentButtonBackgroundPointerOver", "AccentFillColorSecondary"),
        ("AccentButtonBackgroundPressed", "AccentFillColorTertiary"),
        ("ToggleSwitchFillOn", "SystemAccentColorPrimary"),
        ("ToggleSwitchFillOnPointerOver", "AccentFillColorSecondary"),
        ("ToggleSwitchFillOnPressed", "AccentFillColorTertiary"),
        ("CheckBoxCheckBackgroundFillChecked", "SystemAccentColorPrimary"),
        ("CheckBoxCheckBackgroundFillCheckedPointerOver", "AccentFillColorSecondary"),
        ("CheckBoxCheckBackgroundFillCheckedPressed", "AccentFillColorTertiary"),
    ];

    public static AccentOption Resolve(string? name) =>
        AccentOption.All.FirstOrDefault(o =>
            string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? AccentOption.All.First(o => o.Name == DefaultAccentName);

    public static void Apply(string? name)
    {
        var option = Resolve(name);
        if (option.IsSystem)
            ApplicationAccentColorManager.ApplySystemAccent();
        else
            ApplicationAccentColorManager.Apply(option.Color!.Value, ApplicationTheme.Light);

        RefreshDependentBrushes();
    }

    private static void RefreshDependentBrushes()
    {
        var resources = Application.Current?.Resources;
        if (resources is null)
            return;

        var colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        foreach (var (_, colorKey) in DependentBrushes)
        {
            if (colors.ContainsKey(colorKey))
                continue;
            if (resources[colorKey] is Color color)
                colors[colorKey] = color;
        }

        if (colors.Count == 0)
            return;

        foreach (var dict in EnumerateDictionaries(resources))
        {
            foreach (var (brushKey, colorKey) in DependentBrushes)
            {
                if (!colors.TryGetValue(colorKey, out var color))
                    continue;

                try
                {
                    if (!dict.Contains(brushKey))
                        continue;
                }
                catch
                {
                    continue;
                }

                ReplaceBrush(dict, brushKey, color);
            }
        }

        // Root overrides win Application-level DynamicResource lookups.
        foreach (var (brushKey, colorKey) in DependentBrushes)
        {
            if (colors.TryGetValue(colorKey, out var color))
                ReplaceBrush(resources, brushKey, color);
        }
    }

    private static void ReplaceBrush(ResourceDictionary dict, string key, Color color)
    {
        try
        {
            if (dict[key] is SolidColorBrush { IsFrozen: false } live)
            {
                live.Color = color;
                return;
            }
        }
        catch
        {
            // Deferred theme resources can throw on first access.
        }

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        dict[key] = brush;
    }

    private static IEnumerable<ResourceDictionary> EnumerateDictionaries(ResourceDictionary root)
    {
        yield return root;
        foreach (var merged in root.MergedDictionaries)
        {
            foreach (var child in EnumerateDictionaries(merged))
                yield return child;
        }
    }
}
