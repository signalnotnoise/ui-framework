using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Lazily overlays non-hit-testable hint text inside an empty text/password input while keeping the control retained.</summary>
internal sealed class InputPlaceholder : IDisposable
{
    private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached(
        "Controller", typeof(InputPlaceholder), typeof(InputPlaceholder));
    private readonly Border frame;
    private readonly Control control;
    private readonly PlaceholderText overlay;
    private bool disposed;

    private InputPlaceholder(Border frame, Control control, bool multiline)
    {
        this.frame = frame;
        this.control = control;
        overlay = new PlaceholderText
        {
            IsHitTestVisible = false,
            Focusable = false,
            VerticalAlignment = VerticalAlignment.Top,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = multiline ? TextTrimming.None : TextTrimming.CharacterEllipsis
        };

        var hadFocus = control.IsKeyboardFocusWithin;
        var container = new Grid();
        frame.Child = null;
        container.Children.Add(control);
        container.Children.Add(overlay);
        frame.Child = container;
        if (hadFocus) control.Focus();

        frame.SetValue(ControllerProperty, this);
        if (control is TextBox textBox) textBox.TextChanged += OnTextChanged;
        else if (control is PasswordBox passwordBox) passwordBox.PasswordChanged += OnPasswordChanged;
    }

    internal static void Patch(Node node, View view)
    {
        if (node.Control is not Control control) return;
        var existing = GetController(node.Frame);
        if (string.IsNullOrEmpty(view.PlaceholderText))
        {
            existing?.Update(view);
            return;
        }
        (existing ?? new InputPlaceholder(node.Frame, control, view.Kind == ViewKind.TextEditor)).Update(view);
    }

    internal static void Detach(Border frame) => GetController(frame)?.Dispose();

    private static InputPlaceholder? GetController(DependencyObject element) =>
        (InputPlaceholder?)element.GetValue(ControllerProperty);

    private void Update(View view)
    {
        var text = view.PlaceholderText ?? "";
        if (overlay.Text != text) overlay.Text = text;
        if (!overlay.FontSize.Equals(view.TextSize)) overlay.FontSize = view.TextSize;
        var padding = control.Padding;
        var margin = new Thickness(
            Math.Max(0, padding.Left) + 3,
            Math.Max(0, padding.Top) + 1,
            Math.Max(0, padding.Right) + 3,
            Math.Max(0, padding.Bottom) + 1);
        if (overlay.Margin != margin) overlay.Margin = margin;
        if (text.Length == 0)
        {
            if (control.ReadLocalValue(AutomationProperties.HelpTextProperty) != DependencyProperty.UnsetValue)
                control.ClearValue(AutomationProperties.HelpTextProperty);
        }
        else if (AutomationProperties.GetHelpText(control) != text)
        {
            AutomationProperties.SetHelpText(control, text);
        }
        SyncVisibility();
    }

    private void OnTextChanged(object sender, TextChangedEventArgs args) => SyncVisibility();

    private void OnPasswordChanged(object sender, RoutedEventArgs args) => SyncVisibility();

    private void SyncVisibility()
    {
        if (disposed) return;
        var empty = control switch
        {
            TextBox textBox => string.IsNullOrEmpty(textBox.Text),
            PasswordBox passwordBox => string.IsNullOrEmpty(passwordBox.Password),
            _ => false
        };
        var visibility = !string.IsNullOrEmpty(overlay.Text) && empty
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (overlay.Visibility != visibility) overlay.Visibility = visibility;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (control is TextBox textBox) textBox.TextChanged -= OnTextChanged;
        else if (control is PasswordBox passwordBox) passwordBox.PasswordChanged -= OnPasswordChanged;
        control.ClearValue(AutomationProperties.HelpTextProperty);
        frame.ClearValue(ControllerProperty);
    }
}
