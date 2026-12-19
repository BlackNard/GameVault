using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App;

/// <summary>What Geemo wears. In Retro night he has his own colours; every other theme dresses him in its colours.</summary>
public sealed record GeemoColours(Color Screen, Color Glass, Color Body, Color Dark, Color Light, Color Stick, Color Violet, Color Lilac, Color Bone)
{
    public static GeemoColours Original { get; } = new(Hex("#1a1330"), Hex("#3d3058"), Hex("#e8694a"), Hex("#a8432f"), Hex("#ffd36e"),
        Hex("#57467a"), Hex("#6a4fb0"), Hex("#8d73d1"), Hex("#e9dcc0"));

    public static GeemoColours For(ThemeDefinition theme)
    {
        if (theme.Id == ThemeCatalog.DefaultId) return Original;
        Color body = Hex(theme.Primary), line = Hex(theme.Line), accent = Hex(theme.Accent);
        var screen = Mix(Hex(theme.Chrome), Colors.Black, Luma(Hex(theme.Chrome)) > 128 ? 0.85 : 0.2);
        // Light themes have dark accents: brighten until the face reads on the dark screen.
        for (var i = 0; i < 10 && Luma(accent) < 170; i++) accent = Mix(accent, Colors.White, 0.2);
        return new(screen, Mix(screen, line, 0.45), body, Mix(body, Colors.Black, 0.3), accent,
            Mix(line, Colors.Black, 0.2), line, Mix(line, Colors.White, 0.35), Mix(Colors.White, accent, 0.2));
    }

    private static Color Hex(string value) => (Color)ColorConverter.ConvertFromString(value);
    private static double Luma(Color c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
    private static Color Mix(Color from, Color to, double share) => Color.FromRgb(
        (byte)(from.R + (to.R - from.R) * share), (byte)(from.G + (to.G - from.G) * share), (byte)(from.B + (to.B - from.B) * share));
}
