using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace UI_Framework.Wpf;

/// <summary>Placeholder TextBlock that defaults to system GrayText when unthemed and accepts scoped ThemeStyles.</summary>
internal sealed class PlaceholderText : TextBlock
{
    static PlaceholderText()
    {
        TextElement.ForegroundProperty.OverrideMetadata(
            typeof(PlaceholderText),
            new FrameworkPropertyMetadata(SystemColors.GrayTextBrush));
    }

    internal static Style CreateStyle(ThemePalette palette)
    {
        var style = new Style(typeof(PlaceholderText));
        style.Setters.Add(new Setter(TextBlock.ForegroundProperty, palette[nameof(UI_Framework.ThemeTokens.Muted)]));
        return style;
    }
}
