using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class ReusableControlThemeTests
{
    [TestMethod]
    public void ThemeStylesApplyStylesTabsProgressAndLinkAcrossLightDarkAndHighContrast() => StaTestRunner.Run(() =>
    {
        var dark = new ThemeTokens
        {
            Canvas = "#11161B",
            Surface = "#1A2229",
            Ink = "#EAF0F4",
            Muted = "#8FA0AD",
            Border = "#31414D",
            Hover = "#24303B",
            Accent = "#36B37E",
            AccentHover = "#4CC390",
            Focus = "#66A3FF"
        };
        var light = new ThemeTokens();
        var scope = new ThemeScope(dark);
        try
        {
            var selectedTab = new State<int>(0);
            var progress = new State<double>(0.25);
            var indeterminate = new State<bool>(false);
            var linkColor = new State<string?>(null);
            var linkClicks = 0;

            using var host = new ViewHost(() =>
            {
                var linkView = Link("Inspect logs", () => linkClicks++);
                if (linkColor.Value is { } overrideColor) linkView = linkView.Foreground(overrideColor);
                return VStack(
                    Tabs(
                    [
                        new("First", Text("One page").Id("one")),
                        new("Second", Text("Two page").Id("two"))
                    ], selectedTab),
                    indeterminate.Value ? ProgressIndeterminate().Width(200) : Progress(progress.Value).Width(200),
                    linkView
                ).Spacing(8);
            });
            scope.Attach(host);

            var window = new Window { Content = host, Width = 520, Height = 340, Left = -10000, Top = -10000, ShowInTaskbar = false };
            try
            {
                window.Show();
                TestVisualTree.Layout(host);

                var tabControl = TestVisualTree.Find<TabControl>(host).Single();
                var tabItems = tabControl.Items.Cast<TabItem>().ToArray();
                Assert.AreEqual(2, tabItems.Length);
                Assert.AreEqual("First", tabItems[0].Header);
                Assert.AreEqual("Second", tabItems[1].Header);
                Assert.IsNotNull(tabControl.Template.FindName("PART_SelectedContentHost", tabControl));
                AssertColor(dark.Surface, tabControl.Background);
                AssertColor(dark.Surface, tabItems[0].Background);
                AssertColor(dark.Ink, tabItems[0].Foreground);
                AssertColor(dark.Accent, tabItems[0].BorderBrush);
                AssertColor(dark.Muted, tabItems[1].Foreground);
                Assert.AreEqual(Brushes.Transparent, tabItems[1].BorderBrush);

                selectedTab.Value = 1;
                TestVisualTree.Flush();
                AssertColor(dark.Surface, tabItems[1].Background);
                AssertColor(dark.Accent, tabItems[1].BorderBrush);
                Assert.AreEqual(Brushes.Transparent, tabItems[0].Background);
                AssertColor(dark.Muted, tabItems[0].Foreground);
                Assert.AreEqual(Brushes.Transparent, tabItems[0].BorderBrush);

                var progressBar = TestVisualTree.Find<ProgressBar>(host).Single();
                var track = (Border)progressBar.Template.FindName("PART_Track", progressBar);
                var indicator = (Grid)progressBar.Template.FindName("PART_Indicator", progressBar);
                var glow = (Border)progressBar.Template.FindName("PART_GlowRect", progressBar);
                AssertColor(dark.Surface, track.Background);
                AssertColor(dark.Border, track.BorderBrush);
                AssertColor(dark.Accent, progressBar.Foreground);
                var width25 = indicator.ActualWidth;
                Assert.AreEqual(Visibility.Collapsed, glow.Visibility);

                progress.Value = 0.75;
                TestVisualTree.Layout(host);
                var width75 = indicator.ActualWidth;
                Assert.IsTrue(width75 > width25 * 2.0, $"Expected 75% indicator ({width75:F1}) to exceed 2x 25% ({width25:F1}).");

                indeterminate.Value = true;
                TestVisualTree.Layout(host);
                Assert.AreEqual(Visibility.Visible, glow.Visibility);

                var link = TestVisualTree.Find<LinkElement>(host).Single().Link;
                AssertColor(dark.Accent, link.Foreground);
                Assert.AreEqual(TextDecorations.Underline, link.TextDecorations);
                var invoke = (IInvokeProvider)new HyperlinkAutomationPeer(link).GetPattern(PatternInterface.Invoke)!;
                invoke.Invoke();
                Assert.AreEqual(1, linkClicks);

                linkColor.Value = "#E05252";
                TestVisualTree.Flush();
                AssertColor("#E05252", link.Foreground);

                linkColor.Value = null;
                TestVisualTree.Flush();
                AssertColor(dark.Accent, link.Foreground);

                scope.Theme = ThemeStyles.WithSystemHighContrast(light, highContrast: true);
                TestVisualTree.Layout(host);
                AssertColor(scope.Theme.Surface, tabControl.Background);
                AssertColor(scope.Theme.Accent, tabItems[1].BorderBrush);
                AssertColor(scope.Theme.Accent, progressBar.Foreground);
                AssertColor(scope.Theme.Accent, link.Foreground);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            scope.Dispose();
        }
    });

    [TestMethod]
    public void PreserveNativeIsolatesNativeTabsProgressAndHyperlinkFromOuterTheme() => StaTestRunner.Run(() =>
    {
        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Native", Content = new TextBlock { Text = "Content" } });
        var progress = new ProgressBar { Value = 0.4, Maximum = 1 };
        var link = new Hyperlink(new Run("Native link"));
        var linkHost = new TextBlock();
        linkHost.Inlines.Add(link);
        var panel = new StackPanel();
        panel.Children.Add(tabs);
        panel.Children.Add(progress);
        panel.Children.Add(linkHost);

        using var host = new ViewHost(() => WpfUI.Native(() => panel, NativeStyleScope.PreserveNative).Id("island"));
        var theme = new ThemeTokens { Surface = "#121820", Accent = "#22AA66" };
        ThemeStyles.Apply(host, theme);
        TestVisualTree.Layout(host);

        Assert.AreNotSame(host.Resources[typeof(TabControl)], tabs.Style);
        Assert.AreNotSame(host.Resources[typeof(TabItem)], ((TabItem)tabs.Items[0]).Style);
        Assert.AreNotSame(host.Resources[typeof(ProgressBar)], progress.Style);
        Assert.AreNotSame(host.Resources[typeof(Hyperlink)], link.Style);
    });

    private static void AssertColor(string expectedHex, Brush actual)
    {
        Assert.IsInstanceOfType<SolidColorBrush>(actual);
        Assert.AreEqual((Color)ColorConverter.ConvertFromString(expectedHex), ((SolidColorBrush)actual).Color);
    }
}
