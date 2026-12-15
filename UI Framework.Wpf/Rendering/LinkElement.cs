using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>A TextBlock hosting one native Hyperlink so link presentation, keyboard
/// activation and automation come from WPF instead of a restyled button.</summary>
internal sealed class LinkElement : TextBlock
{
    private readonly Hyperlink link;
    private readonly Run run;

    internal LinkElement()
    {
        run = new Run();
        link = new Hyperlink(run) { Focusable = true };
        link.Click += (_, _) => Activated?.Invoke(this, EventArgs.Empty);
        Inlines.Add(link);
        Cursor = Cursors.Hand;
    }

    internal event EventHandler? Activated;
    internal Hyperlink Link => link;

    internal void Update(string text, double fontSize, ContentAlignment alignment, bool singleLine = false)
    {
        if (run.Text != text) run.Text = text;
        if (!TextElement.GetFontSize(this).Equals(fontSize)) TextElement.SetFontSize(this, fontSize);
        var nativeAlignment = alignment switch
        {
            ContentAlignment.Center => System.Windows.TextAlignment.Center,
            ContentAlignment.End => System.Windows.TextAlignment.Right,
            _ => System.Windows.TextAlignment.Left
        };
        if (TextAlignment != nativeAlignment) TextAlignment = nativeAlignment;
        var wrapping = singleLine ? System.Windows.TextWrapping.NoWrap : System.Windows.TextWrapping.Wrap;
        if (TextWrapping != wrapping) TextWrapping = wrapping;
        var trimming = singleLine ? System.Windows.TextTrimming.CharacterEllipsis : System.Windows.TextTrimming.None;
        if (TextTrimming != trimming) TextTrimming = trimming;
    }
}
