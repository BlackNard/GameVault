using System.Windows.Controls;

namespace GameVault.App;

internal static class Corners
{
    /// <summary>Gives a card built in code the theme's corners, as <c>{DynamicResource AppRadius…}</c> does in XAML.</summary>
    public static T Rounded<T>(this T border, string key = "AppRadius") where T : Border
    {
        border.SetResourceReference(Border.CornerRadiusProperty, key);
        return border;
    }
}
