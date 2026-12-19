using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App;

/// <summary>Each theme has its own font. The player can give any part of the app the plain round font instead.</summary>
internal static class AppFonts
{
    // A font in the app is found from this folder; a full address inside the name is only understood by XAML.
    private static readonly Uri Bundled = new("pack://application:,,,/GameVault;component/Assets/Fonts/");
    private const string Fallback = ", Segoe UI Variable, Segoe UI";

    /// <summary>The parts shown in the plain font, as saved in the settings.</summary>
    public static IReadOnlySet<FontArea> Plain { get; set; } = new HashSet<FontArea>();

    public static FontFamily Family(string name) => name switch
    {
        ThemeFonts.Pixel => new FontFamily(Bundled, "./#Pixelify Sans" + Fallback),
        ThemeFonts.Round => new FontFamily(Bundled, "./#Nunito" + Fallback),
        ThemeFonts.Mono => new FontFamily(Bundled, "./#Space Mono" + Fallback),
        _ => new FontFamily(name + Fallback),
    };

    public static void Apply(ResourceDictionary resources, ThemeDefinition theme)
    {
        var own = Family(theme.Font);
        var text = theme.TextFont is { } named ? Family(named) : own;   // retro themes read in an easier font than their titles
        var plain = Family(ThemeFonts.Round);
        foreach (var (area, key) in new[] { (FontArea.Titles, "AppTitleFont"), (FontArea.Controls, "AppControlFont"), (FontArea.Text, "AppBodyFont"), (FontArea.Geemo, "AppGeemoFont") })
            resources[key] = Plain.Contains(area) ? plain : area is FontArea.Text or FontArea.Controls ? text : own;
    }

    public static TextBlock AsTitle(this TextBlock text)
    {
        text.SetResourceReference(TextElement.FontFamilyProperty, "AppTitleFont");
        return text;
    }
}
