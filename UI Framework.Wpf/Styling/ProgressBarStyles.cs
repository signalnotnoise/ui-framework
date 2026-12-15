using System.Windows;
using System.Windows.Controls;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Scoped ProgressBar template driven by ThemeTokens while retaining native RangeBase indicator and automation behavior.</summary>
internal static class ProgressBarStyles
{
    internal static Style Create(ThemeTokens theme, ThemePalette palette)
    {
        var style = new Style(typeof(ProgressBar));
        style.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Accent)]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Border)]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 8.0));

        var radius = new CornerRadius(Math.Min(theme.ControlRadius, 4));
        var template = new ControlTemplate(typeof(ProgressBar));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

        var track = new FrameworkElementFactory(typeof(Border), "PART_Track");
        track.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        track.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        track.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        track.SetValue(Border.CornerRadiusProperty, radius);
        root.AppendChild(track);

        var indicator = new FrameworkElementFactory(typeof(Grid), "PART_Indicator");
        indicator.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        indicator.SetValue(UIElement.ClipToBoundsProperty, true);

        var fill = new FrameworkElementFactory(typeof(Border), "IndicatorFill");
        fill.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        fill.SetValue(Border.CornerRadiusProperty, radius);
        indicator.AppendChild(fill);

        var glow = new FrameworkElementFactory(typeof(Border), "PART_GlowRect");
        glow.SetValue(FrameworkElement.WidthProperty, 64.0);
        glow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        glow.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        glow.SetValue(Border.CornerRadiusProperty, radius);
        glow.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        indicator.AppendChild(glow);

        root.AppendChild(indicator);
        template.VisualTree = root;

        var indeterminate = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = true };
        indeterminate.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "IndicatorFill"));
        indeterminate.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "PART_GlowRect"));
        template.Triggers.Add(indeterminate);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]));
        disabled.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Muted)]));
        template.Triggers.Add(disabled);

        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }
}
