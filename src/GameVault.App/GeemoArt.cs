using System.Windows;
using System.Windows.Media;
using GameVault.Core;

namespace GameVault.App;

/// <summary>Geemo, the little retro monitor: an original vector drawing on a 256 × 256 grid, one face per mood. Its colours are its own and do not
/// follow the theme.</summary>
public static class GeemoArt
{
    private static readonly Brush Cream = Solid("#f2e3c6"), Shade = Solid("#d9c6a3"), Screen = Solid("#3b2f4f"), Amber = Solid("#ffd36e"), Coral = Solid("#ff8a70");

    public static DrawingImage Draw(GeemoMood mood)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            // An invisible square keeps every mood the same size.
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 256, 256));
            dc.DrawRectangle(Shade, null, new Rect(100, 196, 56, 24));
            dc.DrawRoundedRectangle(Cream, null, new Rect(64, 218, 128, 24), 10, 10);
            dc.DrawRoundedRectangle(Cream, null, new Rect(16, 14, 224, 190), 34, 34);
            dc.DrawRoundedRectangle(Screen, null, new Rect(40, 36, 176, 134), 18, 18);
            dc.DrawEllipse(Coral, null, new Point(206, 188), 8, 8);
            Face(dc, mood);
        }
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static void Face(DrawingContext dc, GeemoMood mood)
    {
        var line = new Pen(Amber, 12) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        void Stroke(string path) => dc.DrawGeometry(null, line, Geometry.Parse(path));
        void Eyes(double left, double right, double y, double radius)
        {
            dc.DrawEllipse(Amber, null, new Point(left, y), radius, radius);
            dc.DrawEllipse(Amber, null, new Point(right, y), radius, radius);
        }
        dc.DrawEllipse(Coral, null, new Point(66, 122), 11, 8);
        dc.DrawEllipse(Coral, null, new Point(190, 122), 11, 8);
        switch (mood)
        {
            case GeemoMood.Playing:
                Stroke("M 78,92 Q 94,70 110,92"); Stroke("M 146,92 Q 162,70 178,92");
                dc.DrawGeometry(Amber, null, Geometry.Parse("M 100,118 Q 128,166 156,118 Z"));
                break;
            case GeemoMood.Resting:
                Stroke("M 80,94 L 108,94"); Stroke("M 148,94 L 176,94"); Stroke("M 114,134 Q 128,142 142,134");
                line.Thickness = 7; Stroke("M 182,52 L 200,52 L 182,70 L 200,70");
                break;
            case GeemoMood.Working:
                Eyes(104, 172, 90, 12); Stroke("M 106,136 L 150,136");
                break;
            case GeemoMood.Problem:
                Eyes(94, 162, 100, 11); Stroke("M 78,82 L 108,70"); Stroke("M 178,82 L 148,70"); Stroke("M 106,144 Q 128,122 150,144");
                break;
            case GeemoMood.Party:
                Stroke("M 82,78 L 108,90 L 82,102"); Stroke("M 174,78 L 148,90 L 174,102");
                dc.DrawGeometry(Amber, null, Geometry.Parse("M 98,118 Q 128,170 158,118 Z"));
                dc.DrawEllipse(Coral, null, new Point(62, 54), 6, 6); dc.DrawEllipse(Cream, null, new Point(128, 52), 5, 5); dc.DrawEllipse(Coral, null, new Point(192, 58), 6, 6);
                break;
            default:
                Eyes(94, 162, 92, 14); Stroke("M 100,124 Q 128,152 156,124");
                break;
        }
    }

    private static Brush Solid(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
