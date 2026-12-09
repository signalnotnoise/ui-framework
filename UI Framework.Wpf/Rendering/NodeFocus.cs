using System.Windows;
using System.Windows.Controls;
using UI_Framework;

namespace UI_Framework.Wpf;

/// <summary>Lazily attaches a UI-thread FocusHandle to a mounted frame without holding strong handle references past detach.</summary>
internal sealed class NodeFocus : IDisposable
{
    private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached(
        "Controller", typeof(NodeFocus), typeof(NodeFocus));

    private readonly Border frame;
    private readonly FrameworkElement control;
    private readonly Action<bool?> action;
    private FocusHandle? handle;
    private bool pendingFocus;
    private bool pendingSelectAll;
    private bool loadedHooked;
    private bool disposed;

    private NodeFocus(Border frame, FrameworkElement control)
    {
        this.frame = frame;
        this.control = control;
        action = HandleAction;
        frame.SetValue(ControllerProperty, this);
    }

    internal static void Patch(Node node, FocusHandle? previous, FocusHandle? next)
    {
        if (next is null)
        {
            GetController(node.Frame)?.Dispose();
            return;
        }
        (GetController(node.Frame) ?? new NodeFocus(node.Frame, node.Control)).Bind(next);
    }

    internal static void Detach(Border frame) => GetController(frame)?.Dispose();

    private static NodeFocus? GetController(DependencyObject element) => (NodeFocus?)element.GetValue(ControllerProperty);

    private void Bind(FocusHandle next)
    {
        if (ReferenceEquals(handle, next)) return;
        var previous = handle;
        if (previous is not null) CancelPending();
        handle = next;
        previous?.Detach(action);
        next.Attach(action);
    }

    private void HandleAction(bool? selectAll)
    {
        if (disposed) return;
        if (selectAll is null)
        {
            CancelPending();
            return;
        }
        if (!control.IsLoaded)
        {
            pendingFocus = true;
            pendingSelectAll = selectAll.Value;
            SubscribeLoaded();
            return;
        }
        CancelPending();
        ApplyFocus(selectAll.Value);
    }

    private void ApplyFocus(bool selectAll)
    {
        if (control is LinkElement link)
        {
            link.Link.Focus();
            return;
        }
        var target = control is NativeControlHost native ? native.Element : control;
        target.Focus();
        if (!selectAll) return;
        if (target is TextBox textBox) textBox.SelectAll();
        else if (target is PasswordBox passwordBox) passwordBox.SelectAll();
    }

    private void SubscribeLoaded()
    {
        if (loadedHooked) return;
        loadedHooked = true;
        control.Loaded += OnLoaded;
    }

    private void UnsubscribeLoaded()
    {
        if (!loadedHooked) return;
        loadedHooked = false;
        control.Loaded -= OnLoaded;
    }

    private void CancelPending()
    {
        pendingFocus = false;
        pendingSelectAll = false;
        UnsubscribeLoaded();
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        UnsubscribeLoaded();
        if (disposed || !pendingFocus) return;
        var selectAll = pendingSelectAll;
        pendingFocus = false;
        pendingSelectAll = false;
        ApplyFocus(selectAll);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        CancelPending();
        var current = handle;
        handle = null;
        current?.Detach(action);
        frame.ClearValue(ControllerProperty);
    }
}
