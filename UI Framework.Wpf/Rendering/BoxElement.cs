using System.Windows;
using System.Windows.Input;

namespace UI_Framework.Wpf;

/// <summary>Lightweight non-focusable element for swatches, dividers, circles, and spacers.</summary>
internal sealed class BoxElement : FrameworkElement
{
    internal BoxElement()
    {
        Focusable = false;
        IsHitTestVisible = false;
        KeyboardNavigation.SetIsTabStop(this, false);
    }
}
