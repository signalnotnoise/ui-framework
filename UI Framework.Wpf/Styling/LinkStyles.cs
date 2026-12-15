using System.Windows;
using System.Windows.Documents;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Scoped Hyperlink style driven by ThemeTokens while retaining native click/focus/Invoke behavior.</summary>
internal static class LinkStyles
{
    internal static Style Create(ThemePalette palette)
    {
        var style = new Style(typeof(Hyperlink));
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, palette[nameof(ThemeTokens.Accent)]));
        style.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));

        var hover = new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(TextElement.ForegroundProperty, palette[nameof(ThemeTokens.AccentHover)]));
        style.Triggers.Add(hover);

        var disabled = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(TextElement.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]));
        style.Triggers.Add(disabled);

        return style;
    }
}
