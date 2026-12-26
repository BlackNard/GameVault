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
        // Keep every line on its own side, also when WPF itself changes a paragraph (a new line copies the previous one, keyboard layout changes).
        box.TextChanged += (_, _) => ApplyDirections(box);
        box.SelectionChanged += (_, _) => ApplyDirections(box);
        box.PreviewTextInput += (_, _) => box.Dispatcher.BeginInvoke(new Action(() => ApplyDirections(box)), System.Windows.Threading.DispatcherPriority.Input);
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
        var current = FlowDirection.LeftToRight;
        foreach (var line in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var paragraph = Line(line, current);
            current = paragraph.FlowDirection;
            document.Blocks.Add(paragraph);
        }
        box.Document = document;
    }

    public static string Get(RichTextBox box) =>
        string.Join("\r\n", box.Document.Blocks.OfType<Paragraph>().Select(ParagraphText));

    /// <summary>Gives every paragraph the direction of its own first letter; touches only those that differ.</summary>
    public static void ApplyDirections(RichTextBox box)
    {
        if (applying) return;
        applying = true;
        try {
        var current = FlowDirection.LeftToRight;                // a line with no letters yet carries on from the line above
        foreach (var paragraph in box.Document.Blocks.OfType<Paragraph>())
        {
            var wanted = TextDirection.Of(ParagraphText(paragraph)) is { } rightToLeft ? (rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight) : current;
            current = wanted;
            if (paragraph.FlowDirection != wanted) paragraph.FlowDirection = wanted;
            ClearRunDirections(paragraph.Inlines);
        }
        } finally { applying = false; }
    }

    /// <summary>
    /// WPF stamps every run it types with the direction the line had at that moment, and that stays on the run when the line later changes side,
    /// so the text would keep drawing from the old edge. Runs must follow their line.
    /// </summary>
    private static void ClearRunDirections(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline.ReadLocalValue(Inline.FlowDirectionProperty) != DependencyProperty.UnsetValue) inline.ClearValue(Inline.FlowDirectionProperty);
            if (inline is Span span) ClearRunDirections(span.Inlines);
        }
    }

    [ThreadStatic] private static bool applying;

    public static FlowDirection DirectionOf(string text) =>
        TextDirection.IsRightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private static Paragraph Line(string text, FlowDirection fallback)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0), FlowDirection = TextDirection.Of(text) is { } rightToLeft ? (rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight) : fallback };
        if (text.Length > 0) paragraph.Inlines.Add(new Run(text));
        return paragraph;
    }

    private static string ParagraphText(Paragraph paragraph) =>
        new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text.TrimEnd('\r', '\n');
}
