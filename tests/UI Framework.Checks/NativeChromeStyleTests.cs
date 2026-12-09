using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;

namespace UI_Framework.Checks;

[TestClass]
public sealed class NativeChromeStyleTests
{
    [TestMethod]
    public void ApplyNativeChromeStylesScrollBarsMenusContextMenusAndListBoxItems() => StaTestRunner.Run(() =>
    {
        var theme = new ThemeTokens { Surface = "#FFFFFF", Hover = "#E6F0EC", Accent = "#176B57", Focus = "#387AE0", Border = "#CBD5E1", Ink = "#102030", Muted = "#64748B" };
        var root = new StackPanel();
        ThemeStyles.ApplyNativeChrome(root, theme);

        var verticalScrollBar = new ScrollBar { Orientation = Orientation.Vertical, ViewportSize = 100, Maximum = 400 };
        var horizontalScrollBar = new ScrollBar { Orientation = Orientation.Horizontal, ViewportSize = 100, Maximum = 400 };
        var viewer = new ScrollViewer { Width = 200, Height = 80, VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Visible, Content = new Border { Width = 500, Height = 400 } };

        var topItem = new MenuItem { Header = "File" };
        var checkedSubItem = new MenuItem { Header = "Word Wrap", IsCheckable = true, IsChecked = true, InputGestureText = "Ctrl+W" };
        var childItem = new MenuItem { Header = "Nested" };
        var subHeader = new MenuItem { Header = "View", Items = { childItem } };
        var disabledSubItem = new MenuItem { Header = "Locked", IsEnabled = false };
        var separator = new Separator();
        topItem.Items.Add(checkedSubItem);
        topItem.Items.Add(separator);
        topItem.Items.Add(subHeader);
        topItem.Items.Add(disabledSubItem);
        var menu = new Menu { Items = { topItem } };

        var contextItem = new MenuItem { Header = "Copy", InputGestureText = "Ctrl+C" };
        var contextSubChild = new MenuItem { Header = "Sub Copy" };
        var contextSubHeader = new MenuItem { Header = "More", Items = { contextSubChild } };
        var contextSeparator = new Separator();
        var contextMenu = new ContextMenu { PlacementTarget = root, Items = { contextItem, contextSeparator, contextSubHeader } };
        root.ContextMenu = contextMenu;

        var listBox = new ListBox();
        var item0 = new ListBoxItem { Content = "Row 0" };
        var item1 = new ListBoxItem { Content = "Row 1", IsEnabled = false };
        listBox.Items.Add(item0);
        listBox.Items.Add(item1);

        root.Children.Add(verticalScrollBar);
        root.Children.Add(horizontalScrollBar);
        root.Children.Add(viewer);
        root.Children.Add(menu);
        root.Children.Add(listBox);

        var window = new Window { Content = root, Width = 500, Height = 400, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            window.Show();
            TestVisualTree.Layout(root);

            var vTrack = (Track)verticalScrollBar.Template.FindName("PART_Track", verticalScrollBar);
            var hTrack = (Track)horizontalScrollBar.Template.FindName("PART_Track", horizontalScrollBar);
            Assert.IsTrue(vTrack.IsDirectionReversed);
            Assert.IsFalse(hTrack.IsDirectionReversed);
            Assert.AreEqual(10d, verticalScrollBar.ActualWidth, 0.01);
            Assert.AreEqual(10d, horizontalScrollBar.ActualHeight, 0.01);
            Assert.IsNotNull(TestVisualTree.Find<ScrollBar>(viewer).FirstOrDefault()?.Template.FindName("PART_Track", TestVisualTree.Find<ScrollBar>(viewer).First()));

            Assert.AreSame(root.Resources[typeof(Menu)], menu.Style);
            var palette = (ThemePalette)root.Resources[ThemePalette.ResourceKey];

            contextMenu.IsOpen = true;
            TestVisualTree.Flush();
            Assert.AreSame(root.Resources[typeof(ContextMenu)], contextMenu.Style);
            Assert.AreSame(root.Resources[typeof(MenuItem)], contextItem.Style);
            Assert.AreSame(root.Resources[MenuItem.SeparatorStyleKey], contextSeparator.Style);
            Assert.AreSame(root.Resources[typeof(MenuItem)], contextSubHeader.Style);
            contextSubHeader.IsSubmenuOpen = true;
            TestVisualTree.Flush();
            Assert.AreSame(root.Resources[typeof(MenuItem)], contextSubChild.Style);
            palette.Refresh(true);
            TestVisualTree.Flush();
            Assert.AreEqual(SystemColors.WindowColor, ((SolidColorBrush)contextMenu.Background).Color);
            Assert.AreEqual(SystemColors.WindowTextColor, ((SolidColorBrush)contextMenu.BorderBrush).Color);
            palette.Refresh(false);
            contextSubHeader.IsSubmenuOpen = false;
            contextMenu.IsOpen = false;
            TestVisualTree.Flush();

            topItem.IsSubmenuOpen = true;
            TestVisualTree.Flush();
            Assert.IsTrue(topItem.IsSubmenuOpen);
            Assert.AreSame(root.Resources[MenuItem.SeparatorStyleKey], separator.Style);
            Assert.AreEqual(1d, separator.ActualHeight, 0.01);
            Assert.AreEqual(Visibility.Visible, ((FrameworkElement)checkedSubItem.Template.FindName("CheckMark", checkedSubItem)).Visibility);
            Assert.AreEqual(Visibility.Collapsed, ((FrameworkElement)checkedSubItem.Template.FindName("IconPresenter", checkedSubItem)).Visibility);
            Assert.IsNotNull(subHeader.Template.FindName("SubmenuArrow", subHeader));
            Assert.IsNotNull(subHeader.Template.FindName("PART_Popup", subHeader));
            Assert.AreEqual(Parse(theme.Muted), ((SolidColorBrush)disabledSubItem.Foreground).Color);

            SetState(typeof(MenuItem), checkedSubItem, "IsHighlighted", true);
            Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)checkedSubItem.Background).Color);
            Assert.AreEqual(Parse(theme.Ink), ((SolidColorBrush)checkedSubItem.Foreground).Color);

            palette.Refresh(true);
            TestVisualTree.Flush();
            Assert.AreEqual(SystemColors.HighlightColor, ((SolidColorBrush)checkedSubItem.Background).Color);
            Assert.AreEqual(SystemColors.HighlightTextColor, ((SolidColorBrush)checkedSubItem.Foreground).Color);
            palette.Refresh(false);
            topItem.IsSubmenuOpen = false;

            Assert.AreEqual(Colors.Transparent, ((SolidColorBrush)item0.Background).Color);
            Assert.AreEqual(Colors.Transparent, ((SolidColorBrush)item0.BorderBrush).Color);
            SetState(typeof(UIElement), item0, "IsMouseOver", true);
            Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)item0.Background).Color);
            SetState(typeof(UIElement), item0, "IsMouseOver", false);
            item0.IsSelected = true;
            TestVisualTree.Flush();
            Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)item0.Background).Color);
            Assert.AreEqual(Parse(theme.Accent), ((SolidColorBrush)item0.BorderBrush).Color);
            SetState(typeof(UIElement), item0, "IsKeyboardFocusWithin", true);
            Assert.AreEqual(Parse(theme.Focus), ((SolidColorBrush)item0.BorderBrush).Color);
            SetState(typeof(UIElement), item0, "IsKeyboardFocusWithin", false);
            Assert.AreEqual(Parse(theme.Muted), ((SolidColorBrush)item1.Foreground).Color);
        }
        finally
        {
            window.Close();
        }
    });

    [TestMethod]
    public void ApplyAndApplyNativeChromeSharePaletteRegardlessOfOrderAndRespectPreserveNative() => StaTestRunner.Run(() =>
    {
        var theme = new ThemeTokens { Surface = "#F5F7FA" };
        var root1 = new StackPanel();
        root1.Resources.BeginInit();
        ThemeStyles.Apply(root1, theme);
        ThemeStyles.ApplyNativeChrome(root1, theme);
        root1.Resources.EndInit();

        var root2 = new StackPanel();
        ThemeStyles.ApplyNativeChrome(root2, theme);
        var initialPalette = root2.Resources[ThemePalette.ResourceKey];
        ThemeStyles.Apply(root2, theme);
        Assert.AreSame(initialPalette, root2.Resources[ThemePalette.ResourceKey]);

        var outer = new StackPanel();
        var scroll = new ScrollBar { Orientation = Orientation.Vertical };
        var listItem = new ListBoxItem { Content = "Isolated" };
        var nativePanel = new StackPanel { Children = { scroll, listItem } };
        using var host = new ViewHost(() => WpfUI.Native(() => nativePanel, NativeStyleScope.PreserveNative));
        outer.Children.Add(host);
        ThemeStyles.Apply(outer, theme);
        ThemeStyles.ApplyNativeChrome(outer, theme);
        using var source = new HwndSource(new HwndSourceParameters("Preserve native chrome")
        {
            Width = 300, Height = 200, PositionX = -10000, PositionY = -10000
        });
        source.RootVisual = outer;
        TestVisualTree.Layout(outer);

        Assert.AreNotSame(outer.Resources[typeof(ScrollBar)], scroll.Style);
        Assert.AreNotSame(outer.Resources[typeof(ListBoxItem)], listItem.Style);
    });

    private static Color Parse(string value) => (Color)ColorConverter.ConvertFromString(value);

    private static void SetState(Type ownerType, DependencyObject target, string property, bool value)
    {
        var key = (DependencyPropertyKey)ownerType.GetField(property + "PropertyKey", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        target.SetValue(key, value);
        if (target is FrameworkElement element) element.UpdateLayout();
    }
}
