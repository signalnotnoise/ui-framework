using System.Windows;
using System.Windows.Controls;

namespace UI_Framework.Wpf;

/// <summary>Selects scoped MenuItem or Separator styles across Menu, ContextMenu, and nested submenu popups.</summary>
internal sealed class MenuChromeStyleSelector(Style menuItemStyle, Style separatorStyle) : StyleSelector
{
    public override Style SelectStyle(object item, DependencyObject container) =>
        container is Separator ? separatorStyle : menuItemStyle;
}
