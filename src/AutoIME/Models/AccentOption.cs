using System.Windows.Media;

namespace AutoIME.Models;

public sealed class AccentOption
{
    public required string Name { get; init; }
    public Color? Color { get; init; }
    public Brush PreviewBrush { get; init; } = Brushes.Transparent;
    public bool IsSystem => Color is null;

    public static AccentOption[] All { get; } =
    [
        Create("System", null, MediaColor(0x60, 0x60, 0x60)),
        Create("Blue", MediaColor(0x00, 0x78, 0xD4)),
        Create("Black", MediaColor(0x20, 0x20, 0x20)),
        Create("Teal", MediaColor(0x03, 0x83, 0x87)),
        Create("Green", MediaColor(0x10, 0x7C, 0x10)),
        Create("Purple", MediaColor(0x87, 0x63, 0xB8)),
        Create("Orange", MediaColor(0xCA, 0x50, 0x10)),
        Create("Red", MediaColor(0xC4, 0x2B, 0x1C)),
    ];

    private static Color MediaColor(byte r, byte g, byte b) =>
        System.Windows.Media.Color.FromRgb(r, g, b);

    private static AccentOption Create(string name, Color? color, Color? preview = null)
    {
        var brush = new SolidColorBrush(color ?? preview ?? Colors.Gray);
        brush.Freeze();
        return new AccentOption
        {
            Name = name,
            Color = color,
            PreviewBrush = brush
        };
    }
}
