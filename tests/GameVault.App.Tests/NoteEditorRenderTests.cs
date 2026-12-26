using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GameVault.App;

namespace GameVault.App.Tests;

public sealed class NoteEditorRenderTests
{
    private const string Arabic = "اللعبة تبدأ بشعور جيد بالوحدة";

    [Fact]
    public void English_lines_draw_from_the_left_and_Arabic_lines_from_the_right_whichever_was_typed_first() => InSta(() =>
    {
        foreach (var arabicFirst in new[] { true, false })
        {
            var box = new RichTextBox { Width = 600, Height = 200, FontSize = 16, Background = Brushes.White, Foreground = Brushes.Black, BorderThickness = new Thickness(0), Padding = new Thickness(0) };
            NoteText.Prepare(box);
            box.TextChanged += (_, _) => NoteText.ApplyDirections(box);
            NoteText.Set(box, "");
            Type(box, arabicFirst ? Arabic : "English line one");
            NewLine(box);
            Type(box, arabicFirst ? "English line two" : Arabic);
            NewLine(box);
            Type(box, arabicFirst ? Arabic : "English line three");

            var lines = box.Document.Blocks.OfType<Paragraph>().Select(p => p.FlowDirection).ToArray();
            var expected = arabicFirst
                ? new[] { FlowDirection.RightToLeft, FlowDirection.LeftToRight, FlowDirection.RightToLeft }
                : new[] { FlowDirection.LeftToRight, FlowDirection.RightToLeft, FlowDirection.LeftToRight };
            Assert.Equal(expected, lines);

            box.Measure(new Size(600, 200)); box.Arrange(new Rect(0, 0, 600, 200)); box.UpdateLayout();
            var bitmap = new RenderTargetBitmap(600, 200, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(box);
            var pixels = new byte[600 * 200 * 4];
            bitmap.CopyPixels(pixels, 600 * 4, 0);
            var edges = new List<(int Left, int Right)>();
            foreach (var paragraph in box.Document.Blocks.OfType<Paragraph>())
            {
                var top = (int)Math.Floor(paragraph.ContentStart.GetCharacterRect(LogicalDirection.Forward).Top);
                var bottom = (int)Math.Ceiling(paragraph.ContentStart.GetCharacterRect(LogicalDirection.Forward).Bottom);
                var ink = Enumerable.Range(Math.Max(0, top), Math.Max(1, bottom - top)).SelectMany(y => Enumerable.Range(0, 600).Where(x => pixels[(y * 600 + x) * 4] < 128)).ToArray();
                Assert.NotEmpty(ink);
                edges.Add((ink.Min(), ink.Max()));
            }
            Assert.Equal(3, edges.Count);
            for (var n = 0; n < 3; n++)
            {
                if (expected[n] == FlowDirection.LeftToRight) Assert.True(edges[n].Left < 30, $"line {n + 1} should start at the left edge (arabicFirst={arabicFirst}, left={edges[n].Left})");
                else Assert.True(edges[n].Right > 570, $"line {n + 1} should end at the right edge (arabicFirst={arabicFirst}, right={edges[n].Right})");
            }
        }
    });

    [Fact]
    public void Deleting_the_first_letter_of_a_line_changes_its_side() => InSta(() =>
    {
        var box = new RichTextBox();
        NoteText.Prepare(box);
        box.TextChanged += (_, _) => NoteText.ApplyDirections(box);
        NoteText.Set(box, "");
        Type(box, "Hello");
        var paragraph = box.Document.Blocks.OfType<Paragraph>().Single();
        Assert.Equal(FlowDirection.LeftToRight, paragraph.FlowDirection);
        new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text = "مرحبا Hello";
        Assert.Equal(FlowDirection.RightToLeft, paragraph.FlowDirection);
    });

    private static void Type(RichTextBox box, string text)
    {
        box.CaretPosition = box.Document.ContentEnd.GetPositionAtOffset(-1) ?? box.Document.ContentEnd;
        foreach (var letter in text) { box.CaretPosition = box.Document.ContentEnd.GetPositionAtOffset(-1)!; box.CaretPosition.InsertTextInRun(letter.ToString()); }
    }

    private static void NewLine(RichTextBox box)
    {
        box.CaretPosition = box.Document.ContentEnd.GetPositionAtOffset(-1)!;
        box.CaretPosition.InsertParagraphBreak();
    }

    private static void InSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception exception) { failure = exception; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Headless note render test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
