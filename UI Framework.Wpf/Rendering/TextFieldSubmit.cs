using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace UI_Framework.Wpf;

/// <summary>Lazily attaches single-line TextField Enter submission without overhead on non-submitting editors.</summary>
internal sealed class TextFieldSubmit : IDisposable
{
    private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached(
        "Controller", typeof(TextFieldSubmit), typeof(TextFieldSubmit));

    private readonly Border frame;
    private readonly TextBox input;
    private readonly TextCompositionEventHandler compositionStartedHandler;
    private readonly TextCompositionEventHandler compositionFinishedHandler;
    private Action? submit;
    private bool composing;
    private bool disposed;

    private TextFieldSubmit(Border frame, TextBox input)
    {
        this.frame = frame;
        this.input = input;
        compositionStartedHandler = OnCompositionStarted;
        compositionFinishedHandler = OnCompositionFinished;
        frame.SetValue(ControllerProperty, this);
        input.KeyDown += OnKeyDown;
        input.LostKeyboardFocus += OnLostKeyboardFocus;
        input.AddHandler(TextCompositionManager.PreviewTextInputStartEvent, compositionStartedHandler, handledEventsToo: true);
        input.AddHandler(TextCompositionManager.PreviewTextInputUpdateEvent, compositionStartedHandler, handledEventsToo: true);
        input.AddHandler(TextCompositionManager.PreviewTextInputEvent, compositionFinishedHandler, handledEventsToo: true);
    }

    internal static void Patch(Node node, Action? next)
    {
        if (next is null)
        {
            GetController(node.Frame)?.Dispose();
            return;
        }
        (GetController(node.Frame) ?? new TextFieldSubmit(node.Frame, (TextBox)node.Control)).SetCallback(next);
    }

    internal static void Detach(Border frame) => GetController(frame)?.Dispose();

    private static TextFieldSubmit? GetController(DependencyObject element) =>
        (TextFieldSubmit?)element.GetValue(ControllerProperty);

    private void SetCallback(Action callback) => submit = callback;

    private void OnCompositionStarted(object sender, TextCompositionEventArgs args)
    {
        if (!disposed && ReferenceEquals(args.OriginalSource, input))
            composing = true;
    }

    private void OnCompositionFinished(object sender, TextCompositionEventArgs args)
    {
        if (ReferenceEquals(args.OriginalSource, input))
            composing = false;
    }

    private void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs args) =>
        composing = false;

    private void OnKeyDown(object sender, KeyEventArgs args)
    {
        if (disposed || args.Handled || args.IsRepeat) return;
        if (!ReferenceEquals(args.OriginalSource, input)) return;
        if (args.Key != Key.Return || args.KeyboardDevice.Modifiers != ModifierKeys.None) return;
        if (composing || !input.IsEnabled) return;
        var callback = submit;
        if (callback is null) return;
        args.Handled = true;
        callback();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        submit = null;
        composing = false;
        input.KeyDown -= OnKeyDown;
        input.LostKeyboardFocus -= OnLostKeyboardFocus;
        input.RemoveHandler(TextCompositionManager.PreviewTextInputStartEvent, compositionStartedHandler);
        input.RemoveHandler(TextCompositionManager.PreviewTextInputUpdateEvent, compositionStartedHandler);
        input.RemoveHandler(TextCompositionManager.PreviewTextInputEvent, compositionFinishedHandler);
        frame.ClearValue(ControllerProperty);
    }
}
