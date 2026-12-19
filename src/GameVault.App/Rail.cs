using System.Windows;

namespace GameVault.App;

/// <summary>The side bar's state for its styles (issue #123): whether it shows names beside the icons, and which place the player is in.</summary>
public static class Rail
{
    public const double SlimWidth = 72, WideWidth = 216;

    public static readonly DependencyProperty WideProperty = DependencyProperty.RegisterAttached("Wide", typeof(bool), typeof(Rail),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));
    public static bool GetWide(DependencyObject element) => (bool)element.GetValue(WideProperty);
    public static void SetWide(DependencyObject element, bool value) => element.SetValue(WideProperty, value);

    public static readonly DependencyProperty SelectedProperty = DependencyProperty.RegisterAttached("Selected", typeof(bool), typeof(Rail), new PropertyMetadata(false));
    public static bool GetSelected(DependencyObject element) => (bool)element.GetValue(SelectedProperty);
    public static void SetSelected(DependencyObject element, bool value) => element.SetValue(SelectedProperty, value);
}
