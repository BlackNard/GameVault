using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace GameVault.App;

/// <summary>Body text is always the round font; titles and Geemo's lines use pixel letters unless the Pixel font setting is off.</summary>
internal static class AppFonts
{
    public static void Apply(ResourceDictionary resources, bool pixel) =>
        resources["AppTitleFont"] = resources[pixel ? "AppPixelFont" : "AppBodyFont"];

    public static TextBlock AsTitle(this TextBlock text)
    {
        text.SetResourceReference(TextElement.FontFamilyProperty, "AppTitleFont");
        return text;
    }
}
