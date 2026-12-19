using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GameVault.App;

/// <summary>A border whose picture follows its rounded corners (a plain Border cuts its content square). The corners come from the theme, so they change with it.</summary>
public sealed class RoundedBorder : Border
{
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        if (Child is { } child)
        {
            var radius = Math.Max(0, CornerRadius.TopLeft - BorderThickness.Left);
            child.Clip = new RectangleGeometry(new Rect(child.RenderSize), radius, radius);
        }
        return size;
    }
}
