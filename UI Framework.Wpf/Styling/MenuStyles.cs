using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using UI_Framework;
using WpfBinding = System.Windows.Data.Binding;

namespace UI_Framework.Wpf;

/// <summary>Scoped Menu, ContextMenu, MenuItem, and menu separator styles driven by ThemeTokens.</summary>
internal static class MenuStyles
{
    private static readonly Geometry CheckGeometry = CreateCheckGeometry();

    private static Geometry CreateCheckGeometry()
    {
        var geometry = Geometry.Parse("M 3,8 L 7,12 L 15,4");
        geometry.Freeze();
        return geometry;
    }

    internal static Style CreateMenu(ThemeTokens theme, ThemePalette palette, StyleSelector itemStyleSelector)
    {
        var style = new Style(typeof(Menu));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(ItemsControl.ItemContainerStyleSelectorProperty, itemStyleSelector));
        var template = new ControlTemplate(typeof(Menu));
        var chrome = new FrameworkElementFactory(typeof(Border), "MenuChrome");
        chrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        chrome.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        chrome.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        chrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        chrome.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
        template.VisualTree = chrome;
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    internal static Style CreateContextMenu(ThemeTokens theme, ThemePalette palette,
        Style menuItemStyle, Style separatorStyle, Style scrollBarStyle, StyleSelector itemStyleSelector)
    {
        var style = new Style(typeof(ContextMenu));
        style.Resources[typeof(MenuItem)] = menuItemStyle;
        style.Resources[MenuItem.SeparatorStyleKey] = separatorStyle;
        style.Resources[typeof(ScrollBar)] = scrollBarStyle;
        style.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Border)]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(4)));
        style.Setters.Add(new Setter(ItemsControl.ItemContainerStyleSelectorProperty, itemStyleSelector));
        var template = new ControlTemplate(typeof(ContextMenu));
        var chrome = new FrameworkElementFactory(typeof(Border), "ContextMenuChrome");
        chrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        chrome.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        chrome.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        chrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(theme.ControlRadius));
        chrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        chrome.AppendChild(CreatePopupScrollViewer());
        template.VisualTree = chrome;
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    internal static Style CreateSeparator(ThemePalette palette)
    {
        var style = new Style(typeof(Separator));
        style.Setters.Add(new Setter(FrameworkElement.HeightProperty, 1.0));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(4)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Border)]));
        var template = new ControlTemplate(typeof(Separator));
        var line = new FrameworkElementFactory(typeof(Border));
        line.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        line.SetValue(FrameworkElement.HeightProperty, 1.0);
        template.VisualTree = line;
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    internal static Style CreateMenuItem(ThemeTokens theme, ThemePalette palette, Style scrollBarStyle, Style separatorStyle)
    {
        var style = new Style(typeof(MenuItem));
        style.Resources[typeof(ScrollBar)] = scrollBarStyle;
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(ItemsControl.ItemContainerStyleSelectorProperty, new MenuChromeStyleSelector(style, separatorStyle)));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateSubmenuTemplate(hasSubmenu: false, theme, palette)));

        var topItem = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        topItem.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 4, 8, 4)));
        topItem.Setters.Add(new Setter(Control.TemplateProperty, CreateTopLevelTemplate(hasSubmenu: false, theme, palette)));
        style.Triggers.Add(topItem);

        var topHeader = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        topHeader.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 4, 8, 4)));
        topHeader.Setters.Add(new Setter(Control.TemplateProperty, CreateTopLevelTemplate(hasSubmenu: true, theme, palette)));
        style.Triggers.Add(topHeader);

        var subItem = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuItem };
        subItem.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
        subItem.Setters.Add(new Setter(Control.TemplateProperty, CreateSubmenuTemplate(hasSubmenu: false, theme, palette)));
        style.Triggers.Add(subItem);

        var subHeader = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        subHeader.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
        subHeader.Setters.Add(new Setter(Control.TemplateProperty, CreateSubmenuTemplate(hasSubmenu: true, theme, palette)));
        style.Triggers.Add(subHeader);

        return style;
    }

    private static ControlTemplate CreateTopLevelTemplate(bool hasSubmenu, ThemeTokens theme, ThemePalette palette)
    {
        var template = new ControlTemplate(typeof(MenuItem));
        var chrome = CreateItemChrome(theme);
        var container = new FrameworkElementFactory(typeof(Grid));
        var header = new FrameworkElementFactory(typeof(ContentPresenter), "HeaderPresenter");
        header.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        header.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        header.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        container.AppendChild(header);
        if (hasSubmenu)
            container.AppendChild(CreateSubmenuPopup(PlacementMode.Bottom, theme, palette));
        chrome.AppendChild(container);
        template.VisualTree = chrome;
        AddTrigger(template, MenuItem.IsHighlightedProperty, true, Control.BackgroundProperty, palette.HighlightBackground);
        AddTrigger(template, MenuItem.IsHighlightedProperty, true, Control.ForegroundProperty, palette.HighlightForeground);
        if (hasSubmenu)
            AddTrigger(template, MenuItem.IsSubmenuOpenProperty, true, Control.BackgroundProperty, palette[nameof(ThemeTokens.Pressed)]);
        AddTrigger(template, UIElement.IsEnabledProperty, false, Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]);
        return template;
    }

    private static ControlTemplate CreateSubmenuTemplate(bool hasSubmenu, ThemeTokens theme, ThemePalette palette)
    {
        var template = new ControlTemplate(typeof(MenuItem));
        var chrome = CreateItemChrome(theme);
        var grid = new FrameworkElementFactory(typeof(Grid));
        for (var i = 0; i < 4; i++)
        {
            var width = i switch
            {
                0 => new GridLength(20),
                1 => new GridLength(1, GridUnitType.Star),
                2 => GridLength.Auto,
                _ => new GridLength(14)
            };
            grid.AppendChild(CreateColumn(width));
        }

        var iconPresenter = new FrameworkElementFactory(typeof(ContentPresenter), "IconPresenter");
        iconPresenter.SetValue(ContentPresenter.ContentSourceProperty, "Icon");
        iconPresenter.SetValue(Grid.ColumnProperty, 0);
        iconPresenter.SetValue(FrameworkElement.WidthProperty, 16.0);
        iconPresenter.SetValue(FrameworkElement.HeightProperty, 16.0);
        iconPresenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid.AppendChild(iconPresenter);

        var check = new FrameworkElementFactory(typeof(Path), "CheckMark");
        check.SetValue(Grid.ColumnProperty, 0);
        check.SetValue(Path.DataProperty, CheckGeometry);
        check.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        check.SetValue(Shape.StrokeThicknessProperty, 2.0);
        check.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Round);
        check.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Round);
        check.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        check.SetValue(FrameworkElement.WidthProperty, 16.0);
        check.SetValue(FrameworkElement.HeightProperty, 16.0);
        check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid.AppendChild(check);

        var header = new FrameworkElementFactory(typeof(ContentPresenter), "HeaderPresenter");
        header.SetValue(Grid.ColumnProperty, 1);
        header.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        header.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        header.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid.AppendChild(header);

        var gesture = new FrameworkElementFactory(typeof(TextBlock), "GestureText");
        gesture.SetValue(Grid.ColumnProperty, 2);
        gesture.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        gesture.SetValue(TextBlock.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]);
        gesture.SetValue(FrameworkElement.MarginProperty, new Thickness(16, 0, 4, 0));
        gesture.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid.AppendChild(gesture);

        if (hasSubmenu)
        {
            var arrow = new FrameworkElementFactory(typeof(TextBlock), "SubmenuArrow");
            arrow.SetValue(Grid.ColumnProperty, 3);
            arrow.SetValue(TextBlock.TextProperty, "\u25b8");
            arrow.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
            arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
            arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            grid.AppendChild(arrow);
            grid.AppendChild(CreateSubmenuPopup(PlacementMode.Right, theme, palette));
        }

        chrome.AppendChild(grid);
        template.VisualTree = chrome;

        var checkedTrigger = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        checkedTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "CheckMark"));
        checkedTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "IconPresenter"));
        template.Triggers.Add(checkedTrigger);

        var highlightTrigger = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        highlightTrigger.Setters.Add(new Setter(Control.BackgroundProperty, palette.HighlightBackground));
        highlightTrigger.Setters.Add(new Setter(Control.ForegroundProperty, palette.HighlightForeground));
        highlightTrigger.Setters.Add(new Setter(TextBlock.ForegroundProperty, palette.HighlightForeground, "GestureText"));
        template.Triggers.Add(highlightTrigger);

        var disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabledTrigger.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]));
        disabledTrigger.Setters.Add(new Setter(TextBlock.ForegroundProperty, palette[nameof(ThemeTokens.Muted)], "GestureText"));
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    private static FrameworkElementFactory CreateColumn(GridLength width)
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, width);
        return column;
    }

    private static FrameworkElementFactory CreateItemChrome(ThemeTokens theme)
    {
        var chrome = new FrameworkElementFactory(typeof(Border), "MenuItemChrome");
        chrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        chrome.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        chrome.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        chrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(theme.ControlRadius));
        chrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        return chrome;
    }

    private static FrameworkElementFactory CreateSubmenuPopup(PlacementMode placement, ThemeTokens theme, ThemePalette palette)
    {
        var popup = new FrameworkElementFactory(typeof(Popup), "PART_Popup");
        popup.SetValue(Popup.PlacementProperty, placement);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetBinding(Popup.IsOpenProperty, new WpfBinding("IsSubmenuOpen") { RelativeSource = RelativeSource.TemplatedParent });
        var border = new FrameworkElementFactory(typeof(Border), "SubmenuChrome");
        border.SetValue(Border.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]);
        border.SetValue(Border.BorderBrushProperty, palette[nameof(ThemeTokens.Border)]);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(theme.ControlRadius));
        border.SetValue(Border.PaddingProperty, new Thickness(4));
        border.AppendChild(CreatePopupScrollViewer());
        popup.AppendChild(border);
        return popup;
    }

    private static FrameworkElementFactory CreatePopupScrollViewer()
    {
        var scroll = new FrameworkElementFactory(typeof(ScrollViewer));
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scroll.SetValue(ScrollViewer.CanContentScrollProperty, true);
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        items.SetValue(System.Windows.Input.KeyboardNavigation.DirectionalNavigationProperty, System.Windows.Input.KeyboardNavigationMode.Cycle);
        scroll.AppendChild(items);
        return scroll;
    }

    private static void AddTrigger(ControlTemplate template, DependencyProperty property, object value, DependencyProperty target, object setting)
    {
        var trigger = new Trigger { Property = property, Value = value };
        trigger.Setters.Add(new Setter(target, setting));
        template.Triggers.Add(trigger);
    }
}
