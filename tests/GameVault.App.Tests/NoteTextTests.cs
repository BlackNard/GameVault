using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using GameVault.App;

namespace GameVault.App.Tests;

public sealed class NoteTextTests
{
    [Fact]
    public void Every_line_starts_from_its_own_edge_and_the_text_comes_back_unchanged() => InSta(() =>
    {
        var box = new RichTextBox();
        NoteText.Prepare(box);
        var text = "Signalis, a good feel of solitude.\r\n\r\nسيجنالس، شعور جيد بالوحدة\r\n123 then English";
        NoteText.Set(box, text);

        var directions = box.Document.Blocks.OfType<Paragraph>().Select(p => p.FlowDirection).ToArray();
        Assert.Equal(new[] { FlowDirection.LeftToRight, FlowDirection.LeftToRight, FlowDirection.RightToLeft, FlowDirection.LeftToRight }, directions);
        Assert.Equal(text, NoteText.Get(box));
    });

    [Fact]
    public void A_line_changes_side_when_its_first_letter_changes() => InSta(() =>
    {
        var box = new RichTextBox();
        NoteText.Set(box, "hello");
        var paragraph = box.Document.Blocks.OfType<Paragraph>().Single();
        paragraph.Inlines.Clear();
        paragraph.Inlines.Add(new Run("مرحبا"));
        NoteText.ApplyDirections(box);
        Assert.Equal(FlowDirection.RightToLeft, paragraph.FlowDirection);
        Assert.Equal("مرحبا", NoteText.Get(box));
    });

    [Fact]
    public void Empty_text_is_one_empty_left_to_right_line() => InSta(() =>
    {
        var box = new RichTextBox();
        NoteText.Set(box, "");
        Assert.Equal("", NoteText.Get(box));
        Assert.Equal(FlowDirection.LeftToRight, box.Document.Blocks.OfType<Paragraph>().Single().FlowDirection);
    });

    private static void InSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception exception) { failure = exception; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "Headless note test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
