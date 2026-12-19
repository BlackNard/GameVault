using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App;

/// <summary>Each theme has its own font. The player can give any part of the app the plain round font instead.</summary>
internal static class AppFonts
{
    private const string Bundled = "pack://application:,,,/GameVault;component/Assets/Fonts/#";
    private const string Fallback = ", Segoe UI Variable, Segoe UI";

    /// <summary>The parts shown in the plain font, as saved in the settings.</summary>
    public static IReadOnlySet<FontArea> Plain { get; set; } = new HashSet<FontArea>();

    public static FontFamily Family(string name) => new(name switch
    {
        ThemeFonts.Pixel => Bundled + "Pixelify Sans" + Fallback,
        ThemeFonts.Round => Bundled + "Nunito" + Fallback,
        _ => name + Fallback,
    });

    public static void Apply(ResourceDictionary resources, ThemeDefinition theme)
    {
        var own = Family(theme.Font);
        var plain = Family(ThemeFonts.Round);
        foreach (var (area, key) in new[] { (FontArea.Titles, "AppTitleFont"), (FontArea.Controls, "AppControlFont"), (FontArea.Text, "AppBodyFont"), (FontArea.Geemo, "AppGeemoFont") })
            resources[key] = Plain.Contains(area) ? plain : own;
    }

    public static TextBlock AsTitle(this TextBlock text)
    {
        text.SetResourceReference(TextElement.FontFamilyProperty, "AppTitleFont");
        return text;
    }
}
