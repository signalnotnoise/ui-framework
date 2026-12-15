using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Scoped TabControl and TabItem chrome driven by ThemeTokens while retaining native keyboard/automation behavior.</summary>
internal static class TabStyles
{
    internal static Style CreateTabControl(ThemeTokens theme, ThemePalette palette)
    {
        var style = new Style(typeof(TabControl));
        style.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Border)]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));

        var template = new ControlTemplate(typeof(TabControl));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);

        var headerRow = new FrameworkElementFactory(typeof(RowDefinition));
        headerRow.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        var contentRow = new FrameworkElementFactory(typeof(RowDefinition));
        contentRow.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        root.AppendChild(headerRow);
        root.AppendChild(contentRow);

        var headerPanel = new FrameworkElementFactory(typeof(TabPanel), "HeaderPanel");
        headerPanel.SetValue(Grid.RowProperty, 0);
        headerPanel.SetValue(Panel.ZIndexProperty, 1);
        headerPanel.SetValue(Panel.IsItemsHostProperty, true);
        headerPanel.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        headerPanel.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        root.AppendChild(headerPanel);

        var contentPanel = new FrameworkElementFactory(typeof(Border), "ContentPanel");
        contentPanel.SetValue(Grid.RowProperty, 1);
        contentPanel.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        contentPanel.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        contentPanel.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        contentPanel.SetValue(Border.CornerRadiusProperty, new CornerRadius(0, theme.ControlRadius, theme.ControlRadius, theme.ControlRadius));
        contentPanel.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        contentPanel.SetValue(KeyboardNavigation.TabIndexProperty, 2);
        contentPanel.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), "PART_SelectedContentHost");
        presenter.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        presenter.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPanel.AppendChild(presenter);
        root.AppendChild(contentPanel);

        template.VisualTree = root;
        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]));
        template.Triggers.Add(disabled);

        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    internal static Style CreateTabItem(ThemeTokens theme, ThemePalette palette)
    {
        var style = new Style(typeof(TabItem));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 2)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(theme.ControlPadding, 8, theme.ControlPadding, 8)));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));

        var template = new ControlTemplate(typeof(TabItem));
        var chrome = new FrameworkElementFactory(typeof(Border), "Chrome");
        chrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        chrome.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        chrome.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        chrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        chrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(theme.ControlRadius, theme.ControlRadius, 0, 0));
        chrome.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

        var content = new FrameworkElementFactory(typeof(ContentPresenter), "ContentSite");
        content.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        content.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        chrome.AppendChild(content);
        template.VisualTree = chrome;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Hover)]));
        hover.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        style.Triggers.Add(hover);

        var selected = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        selected.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]));
        selected.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        selected.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Accent)]));
        style.Triggers.Add(selected);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Focus)]));
        focused.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1, 1, 1, 2)));
        style.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]));
        disabled.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        disabled.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Triggers.Add(disabled);

        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }
}
