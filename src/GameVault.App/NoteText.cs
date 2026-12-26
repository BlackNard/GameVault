using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using GameVault.Core;

namespace GameVault.App;

/// <summary>
/// Plain note text in a RichTextBox, one paragraph per line, so each line starts from its own edge
/// (left for English, right for Arabic or Hebrew). Only the text is ever stored; no formatting survives.
/// </summary>
public static class NoteText
{
    public static void Prepare(RichTextBox box)
    {
        box.AcceptsTab = true;
        foreach (var command in new RoutedCommand[] { EditingCommands.ToggleBold, EditingCommands.ToggleItalic, EditingCommands.ToggleUnderline })
            box.CommandBindings.Add(new CommandBinding(command, (_, _) => { }, (_, e) => { e.CanExecute = false; e.Handled = true; }));
        DataObject.AddPastingHandler(box, (_, e) =>
        {
            var text = e.DataObject.GetData(DataFormats.UnicodeText) as string ?? e.DataObject.GetData(DataFormats.Text) as string;
            if (text is null) { e.CancelCommand(); return; }
            var data = new DataObject();
            data.SetData(DataFormats.UnicodeText, text);
            e.DataObject = data;
            e.FormatToApply = DataFormats.UnicodeText;
        });
    }

    public static void Set(RichTextBox box, string text)
    {
        var document = new FlowDocument { PagePadding = new Thickness(0) };
        foreach (var line in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            document.Blocks.Add(Line(line));
        box.Document = document;
    }

    public static string Get(RichTextBox box) =>
        string.Join("\r\n", box.Document.Blocks.OfType<Paragraph>().Select(ParagraphText));

    /// <summary>Gives every paragraph the direction of its own first letter; touches only those that differ.</summary>
    public static void ApplyDirections(RichTextBox box)
    {
        foreach (var paragraph in box.Document.Blocks.OfType<Paragraph>())
        {
            var wanted = DirectionOf(ParagraphText(paragraph));
            if (paragraph.FlowDirection != wanted) paragraph.FlowDirection = wanted;
        }
    }

    public static FlowDirection DirectionOf(string text) =>
        TextDirection.IsRightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private static Paragraph Line(string text)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0), FlowDirection = DirectionOf(text) };
        if (text.Length > 0) paragraph.Inlines.Add(new Run(text));
        return paragraph;
    }

    private static string ParagraphText(Paragraph paragraph) =>
        new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text.TrimEnd('\r', '\n');
}
