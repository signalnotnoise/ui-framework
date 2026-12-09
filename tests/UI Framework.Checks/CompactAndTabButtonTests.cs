using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class CompactAndTabButtonTests
{
    private static readonly VectorIcon plus = new("M 12,4 V 20 M 4,12 H 20", strokeWidth: 2);

    [DataTestMethod]
    [DataRow(32d, 16d)]
    [DataRow(20d, 12d)]
    public void CompactIconButtonSizesToFrameWithZeroPaddingAndPreservesStates(double size, double iconSize) => StaTestRunner.Run(() =>
    {
        var theme = new ThemeTokens();
        var clicks = 0;
        var compact = true;
        var enabled = true;
        using var host = new ViewHost(() => IconButton(plus, "Zoom", () => clicks++)
            .ButtonStyle(ButtonStyleKind.Quiet)
            .Compact(compact)
            .FontSize(iconSize)
            .IsEnabled(enabled)
            .Width(size)
            .Height(size));
        ThemeStyles.Apply(host, theme);
        using var source = new HwndSource(new HwndSourceParameters("Compact button")
        {
            Width = 120, Height = 120, PositionX = -10000, PositionY = -10000, WindowStyle = unchecked((int)0x80000000)
        });
        source.RootVisual = host;
        host.Measure(new Size(120, 120));
        host.Arrange(new Rect(0, 0, 120, 120));
        host.UpdateLayout();

        var button = TestVisualTree.Find<Button>(host).Single();
        var icon = TestVisualTree.Find<IconElement>(button).Single();
        Assert.AreEqual(size, button.ActualWidth, 0.01);
        Assert.AreEqual(size, button.ActualHeight, 0.01);
        Assert.AreEqual(new Thickness(0), button.Padding);
        Assert.AreEqual(HorizontalAlignment.Stretch, button.HorizontalAlignment);
        var chrome = (Border)button.Template.FindName("Chrome", button);
        Assert.AreEqual(new Thickness(0), chrome.Padding);
        var bounds = icon.TransformToAncestor(button).TransformBounds(new Rect(icon.RenderSize));
        Assert.IsTrue(bounds.Left >= 0 && bounds.Top >= 0 && bounds.Right <= button.ActualWidth && bounds.Bottom <= button.ActualHeight,
            $"Icon bounds {bounds} exceed compact target {button.RenderSize}.");

        var peer = new ButtonAutomationPeer(button);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
        TestVisualTree.Flush();
        Assert.AreEqual(1, clicks);

        SetState(typeof(UIElement), button, "IsMouseOver", true);
        Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)chrome.Background).Color);
        SetState(typeof(UIElement), button, "IsMouseOver", false);
        SetState(typeof(ButtonBase), button, "IsPressed", true);
        Assert.AreEqual(Parse(theme.Pressed), ((SolidColorBrush)chrome.Background).Color);
        SetState(typeof(ButtonBase), button, "IsPressed", false);
        SetState(typeof(UIElement), button, "IsKeyboardFocused", true);
        Assert.AreEqual(Parse(theme.Focus), ((SolidColorBrush)chrome.BorderBrush).Color);
        SetState(typeof(UIElement), button, "IsKeyboardFocused", false);

        enabled = false;
        host.Refresh();
        TestVisualTree.Flush();
        Assert.AreEqual(Parse(theme.Muted), ((SolidColorBrush)button.Foreground).Color);

        var palette = (ThemePalette)host.Resources[ThemePalette.ResourceKey];
        palette.Refresh(true);
        TestVisualTree.Flush();
        Assert.AreEqual(SystemColors.GrayTextColor, ((SolidColorBrush)button.Foreground).Color);
        palette.Refresh(false);
        enabled = true;

        compact = false;
        host.Refresh();
        host.Measure(new Size(120, 120));
        host.Arrange(new Rect(0, 0, 120, 120));
        host.UpdateLayout();
        Assert.AreSame(button, TestVisualTree.Find<Button>(host).Single());
        Assert.AreEqual(new Thickness(12, 6, 12, 6), button.Padding);
        Assert.AreEqual(HorizontalAlignment.Left, button.HorizontalAlignment);
        Assert.IsTrue(button.MinHeight == 36d || button.ActualHeight >= 36d);
    });

    [TestMethod]
    public void TabAndSelectedButtonsStyleSelectionStatesAndRetainIdentity() => StaTestRunner.Run(() =>
    {
        var theme = new ThemeTokens();
        var active = 0;
        var tabEnabled = true;
        using var host = new ViewHost(() => HStack(
            Button("Files", () => active = 0).ButtonStyle(ButtonStyleKind.Tab).IsSelected(active == 0).Id("tab0"),
            Button("Output", () => active = 1).ButtonStyle(ButtonStyleKind.Tab).IsSelected(active == 1).IsEnabled(tabEnabled).Id("tab1"),
            Button("Quiet", () => { }).ButtonStyle(ButtonStyleKind.Quiet).IsSelected(true).Id("quiet"),
            Button("Secondary", () => { }).ButtonStyle(ButtonStyleKind.Secondary).IsSelected(true).Id("secondary"),
            Button("Primary", () => { }).ButtonStyle(ButtonStyleKind.Primary).IsSelected(true).Id("primary")
        ));
        ThemeStyles.Apply(host, theme);
        TestVisualTree.Layout(host);

        var buttons = TestVisualTree.Find<Button>(host).ToArray();
        var tab0 = buttons[0];
        var tab1 = buttons[1];
        var quiet = buttons[2];
        var secondary = buttons[3];
        var primary = buttons[4];

        var chrome0 = (Border)tab0.Template.FindName("Chrome", tab0);
        var chrome1 = (Border)tab1.Template.FindName("Chrome", tab1);
        Assert.AreEqual(new CornerRadius(theme.ControlRadius, theme.ControlRadius, 0, 0), chrome0.CornerRadius);
        Assert.AreEqual(new Thickness(0, 0, 0, 2), chrome0.BorderThickness);
        Assert.AreEqual(Parse(theme.Surface), ((SolidColorBrush)chrome0.Background).Color);
        Assert.AreEqual(Parse(theme.Accent), ((SolidColorBrush)chrome0.BorderBrush).Color);
        Assert.AreEqual(Parse(theme.Ink), ((SolidColorBrush)tab0.Foreground).Color);

        Assert.AreEqual(Colors.Transparent, ((SolidColorBrush)chrome1.Background).Color);
        Assert.AreEqual(Colors.Transparent, ((SolidColorBrush)chrome1.BorderBrush).Color);

        Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)quiet.Background).Color);
        Assert.AreEqual(Parse(theme.Accent), ((SolidColorBrush)quiet.BorderBrush).Color);
        Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)secondary.Background).Color);
        Assert.AreEqual(Parse(theme.Accent), ((SolidColorBrush)secondary.BorderBrush).Color);
        Assert.AreEqual(Parse(theme.Accent), ((SolidColorBrush)primary.Background).Color);
        Assert.AreEqual(Parse(theme.OnAccent), ((SolidColorBrush)primary.Foreground).Color);

        SetState(typeof(UIElement), tab1, "IsMouseOver", true);
        Assert.AreEqual(Parse(theme.Hover), ((SolidColorBrush)chrome1.Background).Color);
        SetState(typeof(UIElement), tab1, "IsMouseOver", false);

        SetState(typeof(UIElement), tab1, "IsKeyboardFocused", true);
        Assert.AreEqual(Parse(theme.Focus), ((SolidColorBrush)chrome1.BorderBrush).Color);
        Assert.AreEqual(new Thickness(1, 1, 1, 2), chrome1.BorderThickness);
        SetState(typeof(UIElement), tab1, "IsKeyboardFocused", false);

        active = 1;
        host.Refresh();
        TestVisualTree.Layout(host);
        Assert.AreSame(tab0, TestVisualTree.Find<Button>(host).First());
        Assert.AreSame(tab1, TestVisualTree.Find<Button>(host).Skip(1).First());
        Assert.AreEqual(Colors.Transparent, ((SolidColorBrush)chrome0.Background).Color);
        Assert.AreEqual(Parse(theme.Surface), ((SolidColorBrush)chrome1.Background).Color);
        Assert.AreEqual(Parse(theme.Accent), ((SolidColorBrush)chrome1.BorderBrush).Color);

        var palette = (ThemePalette)host.Resources[ThemePalette.ResourceKey];
        palette.Refresh(true);
        TestVisualTree.Flush();
        Assert.AreEqual(SystemColors.WindowColor, ((SolidColorBrush)chrome1.Background).Color);
        Assert.AreEqual(SystemColors.HighlightColor, ((SolidColorBrush)chrome1.BorderBrush).Color);
        Assert.AreEqual(SystemColors.WindowTextColor, ((SolidColorBrush)tab1.Foreground).Color);
        palette.Refresh(false);

        tabEnabled = false;
        host.Refresh();
        TestVisualTree.Flush();
        Assert.AreEqual(Parse(theme.Muted), ((SolidColorBrush)tab1.Foreground).Color);
    });

    private static Color Parse(string value) => (Color)ColorConverter.ConvertFromString(value);

    private static void SetState(Type ownerType, Button button, string property, bool value)
    {
        var key = (DependencyPropertyKey)ownerType.GetField(property + "PropertyKey", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        button.SetValue(key, value);
        button.UpdateLayout();
    }
}
