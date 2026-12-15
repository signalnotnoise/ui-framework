using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Installs scoped native styles without changing application-wide resources.</summary>
public static class ThemeStyles
{
    public static readonly DependencyProperty AppearanceProperty = DependencyProperty.RegisterAttached(
        "Appearance", typeof(ButtonStyleKind), typeof(ThemeStyles), new PropertyMetadata(ButtonStyleKind.Secondary));
    public static readonly DependencyProperty CompactProperty = DependencyProperty.RegisterAttached(
        "Compact", typeof(bool), typeof(ThemeStyles), new PropertyMetadata(false));
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.RegisterAttached(
        "IsSelected", typeof(bool), typeof(ThemeStyles), new PropertyMetadata(false));

    public static void SetAppearance(DependencyObject target, ButtonStyleKind value) => target.SetValue(AppearanceProperty, value);
    public static ButtonStyleKind GetAppearance(DependencyObject target) => (ButtonStyleKind)target.GetValue(AppearanceProperty);
    public static void SetCompact(DependencyObject target, bool value) => target.SetValue(CompactProperty, value);
    public static bool GetCompact(DependencyObject target) => (bool)target.GetValue(CompactProperty);
    public static void SetIsSelected(DependencyObject target, bool value) => target.SetValue(IsSelectedProperty, value);
    public static bool GetIsSelected(DependencyObject target) => (bool)target.GetValue(IsSelectedProperty);

    /// <summary>Maps ThemeTokens (including StatusTokens) to Windows system colors when High Contrast is active.</summary>
    public static ThemeTokens WithSystemHighContrast(ThemeTokens theme, bool? highContrast = null)
    {
        ArgumentNullException.ThrowIfNull(theme);
        theme.Validate();
        ThemePalette.ValidateColors(theme);
        if (!(highContrast ?? SystemParameters.HighContrast)) return theme;
        var window = FormatColor(SystemColors.WindowColor);
        var windowText = FormatColor(SystemColors.WindowTextColor);
        var grayText = FormatColor(SystemColors.GrayTextColor);
        var highlight = FormatColor(SystemColors.HighlightColor);
        var highlightText = FormatColor(SystemColors.HighlightTextColor);
        return theme with
        {
            Canvas = window,
            Surface = window,
            Hover = window,
            Pressed = window,
            Ink = windowText,
            Border = windowText,
            Muted = grayText,
            Focus = highlight,
            Accent = highlight,
            AccentHover = highlight,
            AccentPressed = highlight,
            OnAccent = highlightText,
            Status = new StatusTokens
            {
                Success = windowText,
                SuccessSurface = window,
                Warning = windowText,
                WarningSurface = window,
                Danger = windowText,
                DangerSurface = window,
                Info = windowText,
                InfoSurface = window
            }
        };
    }

    public static void Apply(FrameworkElement root, ThemeTokens theme)
    {
        ApplyScoped(root, theme, static (resources, tokens, palette) =>
        {
            resources[typeof(Button)] = ButtonStyle(tokens, palette);
            resources[typeof(TextBox)] = TextBoxStyles.Create(tokens);
            resources[typeof(PasswordBox)] = InputStyle(typeof(PasswordBox), tokens, palette);
            resources[typeof(ComboBox)] = PickerStyles.Create(BaseStyle(typeof(ComboBox), tokens, palette), tokens, palette);
            resources[typeof(CheckBox)] = ToggleStyles.Create(tokens, palette);
            resources[typeof(IconButtonContent)] = IconButtonContent.CreateStyle(tokens.Icons);
            resources[typeof(TabControl)] = TabStyles.CreateTabControl(tokens, palette);
            resources[typeof(TabItem)] = TabStyles.CreateTabItem(tokens, palette);
            resources[typeof(ProgressBar)] = ProgressBarStyles.Create(tokens, palette);
            resources[typeof(Hyperlink)] = LinkStyles.Create(palette);
            resources[typeof(PlaceholderText)] = PlaceholderText.CreateStyle(palette);
        });
    }

    /// <summary>Installs scoped styles for standard WPF ScrollBar, Menu, ContextMenu, MenuItem, and ListBoxItem chrome.</summary>
    public static void ApplyNativeChrome(FrameworkElement root, ThemeTokens theme)
    {
        ApplyScoped(root, theme, static (resources, tokens, palette) =>
        {
            var scrollBarStyle = ScrollBarStyles.Create(palette);
            var separatorStyle = MenuStyles.CreateSeparator(palette);
            var menuItemStyle = MenuStyles.CreateMenuItem(tokens, palette, scrollBarStyle, separatorStyle);
            var itemStyleSelector = new MenuChromeStyleSelector(menuItemStyle, separatorStyle);
            resources[typeof(ScrollBar)] = scrollBarStyle;
            resources[typeof(Menu)] = MenuStyles.CreateMenu(tokens, palette, itemStyleSelector);
            resources[typeof(ContextMenu)] = MenuStyles.CreateContextMenu(tokens, palette, menuItemStyle, separatorStyle, scrollBarStyle, itemStyleSelector);
            resources[typeof(MenuItem)] = menuItemStyle;
            resources[MenuItem.SeparatorStyleKey] = separatorStyle;
            resources[typeof(ListBoxItem)] = ListBoxItemStyles.Create(tokens, palette);
        });
    }

    private static void ApplyScoped(FrameworkElement root, ThemeTokens theme, Action<ResourceDictionary, ThemeTokens, ThemePalette> install)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(theme);
        theme.Validate();
        var resources = root.Resources;
        var ownsInitialization = false;
        try
        {
            resources.BeginInit();
            ownsInitialization = true;
        }
        catch (InvalidOperationException)
        {
            // WPF rejects nested BeginInit. Join the caller's existing update;
            // only the caller may end that initialization scope.
        }
        try
        {
            var palette = resources[ThemePalette.ResourceKey] as ThemePalette;
            if (palette is null || !palette.SourceTheme.Equals(theme))
            {
                palette = new ThemePalette(theme, root);
                resources[ThemePalette.ResourceKey] = palette;
            }
            palette.Refresh(SystemParameters.HighContrast);
            install(resources, theme, palette);
        }
        finally
        {
            if (ownsInitialization) resources.EndInit();
        }
    }

    private static string FormatColor(Color color) => color.A == byte.MaxValue
        ? $"#{color.R:X2}{color.G:X2}{color.B:X2}"
        : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    private static FrameworkElementFactory Border(ThemeTokens theme)
    {
        var border = new FrameworkElementFactory(typeof(Border), "Chrome");
        border.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(theme.ControlRadius));
        border.SetValue(System.Windows.Controls.Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(System.Windows.Controls.Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(System.Windows.Controls.Border.PaddingProperty, new Thickness(theme.ControlPadding));
        return border;
    }

    private static Style BaseStyle(Type type, ThemeTokens theme, ThemePalette palette, double minimumHeight = 36)
    {
        var style = new Style(type);
        style.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]));
        style.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Border)]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(theme.ControlPadding)));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, minimumHeight));
        return style;
    }

    private static void State(ControlTemplate template, DependencyProperty property, object value, DependencyProperty target, object setting)
    {
        var trigger = new Trigger { Property = property, Value = value };
        trigger.Setters.Add(new Setter(target, setting));
        template.Triggers.Add(trigger);
    }

    private static Style ButtonStyle(ThemeTokens theme, ThemePalette palette)
    {
        var style = BaseStyle(typeof(Button), theme, palette, minimumHeight: 0);
        // Keep the usual minimum for automatic sizing, but let a native explicit
        // Height or Compact opt-in define compact chrome. Local MinHeight still wins.
        var automaticHeight = new MultiTrigger();
        automaticHeight.Conditions.Add(new Condition(FrameworkElement.HeightProperty, double.NaN));
        automaticHeight.Conditions.Add(new Condition(CompactProperty, false));
        automaticHeight.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 36.0));
        style.Triggers.Add(automaticHeight);
        var template = new ControlTemplate(typeof(Button));
        var border = Border(theme);
        border.SetValue(System.Windows.Controls.Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var content = new FrameworkElementFactory(typeof(ButtonContentPresenter), "ButtonContent");
        content.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        content.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        content.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ContentControl.ContentTemplateSelectorProperty));
        content.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ContentControl.ContentStringFormatProperty));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content);
        template.VisualTree = border;
        var quiet = new Trigger { Property = AppearanceProperty, Value = ButtonStyleKind.Quiet };
        quiet.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        quiet.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        template.Triggers.Add(quiet);
        var tab = new Trigger { Property = AppearanceProperty, Value = ButtonStyleKind.Tab };
        tab.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        tab.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        tab.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 2)));
        tab.Setters.Add(new Setter(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(theme.ControlRadius, theme.ControlRadius, 0, 0), "Chrome"));
        template.Triggers.Add(tab);
        var selected = new Trigger { Property = IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Hover)]));
        selected.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Accent)]));
        template.Triggers.Add(selected);
        var selectedTab = new MultiTrigger();
        selectedTab.Conditions.Add(new Condition(AppearanceProperty, ButtonStyleKind.Tab));
        selectedTab.Conditions.Add(new Condition(IsSelectedProperty, true));
        selectedTab.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]));
        selectedTab.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Accent)]));
        selectedTab.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.Ink)]));
        template.Triggers.Add(selectedTab);
        State(template, UIElement.IsMouseOverProperty, true, Control.BackgroundProperty, palette[nameof(ThemeTokens.Hover)]);
        State(template, ButtonBase.IsPressedProperty, true, Control.BackgroundProperty, palette[nameof(ThemeTokens.Pressed)]);
        var primary = new Trigger { Property = AppearanceProperty, Value = ButtonStyleKind.Primary };
        primary.Setters.Add(new Setter(Control.BackgroundProperty, palette[nameof(ThemeTokens.Accent)]));
        primary.Setters.Add(new Setter(Control.ForegroundProperty, palette[nameof(ThemeTokens.OnAccent)]));
        primary.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Accent)]));
        template.Triggers.Add(primary);
        foreach (var (property, color) in new[] { (UIElement.IsMouseOverProperty, nameof(ThemeTokens.AccentHover)), (ButtonBase.IsPressedProperty, nameof(ThemeTokens.AccentPressed)) })
        {
            var trigger = new MultiTrigger();
            trigger.Conditions.Add(new Condition(AppearanceProperty, ButtonStyleKind.Primary));
            trigger.Conditions.Add(new Condition(property, true));
            trigger.Setters.Add(new Setter(Control.BackgroundProperty, palette[color]));
            template.Triggers.Add(trigger);
        }
        State(template, UIElement.IsKeyboardFocusedProperty, true, Control.BorderBrushProperty, palette[nameof(ThemeTokens.Focus)]);
        var focusedTab = new MultiTrigger();
        focusedTab.Conditions.Add(new Condition(AppearanceProperty, ButtonStyleKind.Tab));
        focusedTab.Conditions.Add(new Condition(UIElement.IsKeyboardFocusedProperty, true));
        focusedTab.Setters.Add(new Setter(Control.BorderBrushProperty, palette[nameof(ThemeTokens.Focus)]));
        focusedTab.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1, 1, 1, 2)));
        template.Triggers.Add(focusedTab);
        State(template, UIElement.IsEnabledProperty, false, Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]);
        State(template, UIElement.IsEnabledProperty, false, Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]);
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    private static Style InputStyle(Type type, ThemeTokens theme, ThemePalette palette)
    {
        var style = BaseStyle(type, theme, palette);
        var template = new ControlTemplate(type);
        var border = Border(theme);
        // TextBox/PasswordBox already apply their Padding to the native editing
        // content. Applying it again on the border clips compact query fields.
        border.SetValue(System.Windows.Controls.Border.PaddingProperty, new Thickness(0));
        border.AppendChild(new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost"));
        template.VisualTree = border;
        State(template, UIElement.IsMouseOverProperty, true, Control.BorderBrushProperty, palette[nameof(ThemeTokens.Muted)]);
        State(template, UIElement.IsKeyboardFocusWithinProperty, true, Control.BorderBrushProperty, palette[nameof(ThemeTokens.Focus)]);
        State(template, UIElement.IsEnabledProperty, false, Control.ForegroundProperty, palette[nameof(ThemeTokens.Muted)]);
        State(template, UIElement.IsEnabledProperty, false, Control.BackgroundProperty, palette[nameof(ThemeTokens.Surface)]);
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }
}
