using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class ThemePropagationTests
{
    private static string FormatColor(Color color) => color.A == byte.MaxValue
        ? $"#{color.R:X2}{color.G:X2}{color.B:X2}"
        : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    [TestMethod]
    public void WithSystemHighContrastMapsAllTokensWhenActiveAndPreservesScales()
    {
        var theme = new ThemeTokens
        {
            Spacing = new() { Medium = 15 },
            Typography = new() { Body = 17 },
            Radii = new() { Medium = 9 },
            Icons = new() { Small = 18 },
            ControlRadius = 9,
            ControlPadding = 11
        };
        Assert.AreSame(theme, ThemeStyles.WithSystemHighContrast(theme, highContrast: false));
        Assert.ThrowsException<FormatException>(() =>
            ThemeStyles.WithSystemHighContrast(theme with { Ink = "not-a-color" }, highContrast: false));

        var mapped = ThemeStyles.WithSystemHighContrast(theme, highContrast: true);
        var window = FormatColor(SystemColors.WindowColor);
        var windowText = FormatColor(SystemColors.WindowTextColor);
        var grayText = FormatColor(SystemColors.GrayTextColor);
        var highlight = FormatColor(SystemColors.HighlightColor);
        var highlightText = FormatColor(SystemColors.HighlightTextColor);

        Assert.AreEqual(window, mapped.Canvas);
        Assert.AreEqual(window, mapped.Surface);
        Assert.AreEqual(window, mapped.Hover);
        Assert.AreEqual(window, mapped.Pressed);
        Assert.AreEqual(windowText, mapped.Ink);
        Assert.AreEqual(windowText, mapped.Border);
        Assert.AreEqual(grayText, mapped.Muted);
        Assert.AreEqual(highlight, mapped.Focus);
        Assert.AreEqual(highlight, mapped.Accent);
        Assert.AreEqual(highlight, mapped.AccentHover);
        Assert.AreEqual(highlight, mapped.AccentPressed);
        Assert.AreEqual(highlightText, mapped.OnAccent);
        Assert.AreEqual(windowText, mapped.Status.Success);
        Assert.AreEqual(window, mapped.Status.SuccessSurface);
        Assert.AreEqual(windowText, mapped.Status.Warning);
        Assert.AreEqual(window, mapped.Status.WarningSurface);
        Assert.AreEqual(windowText, mapped.Status.Danger);
        Assert.AreEqual(window, mapped.Status.DangerSurface);
        Assert.AreEqual(windowText, mapped.Status.Info);
        Assert.AreEqual(window, mapped.Status.InfoSurface);
        Assert.AreSame(theme.Spacing, mapped.Spacing);
        Assert.AreSame(theme.Typography, mapped.Typography);
        Assert.AreSame(theme.Radii, mapped.Radii);
        Assert.AreSame(theme.Icons, mapped.Icons);
        Assert.AreEqual(9d, mapped.ControlRadius);
        Assert.AreEqual(11d, mapped.ControlPadding);
    }

    [TestMethod]
    public void ThemeScopePropagatesUpdatesAndContrastAcrossMultipleHostsWithoutDoubleBuilds() => StaTestRunner.Run(() =>
    {
        var initial = new ThemeTokens { Surface = "#F8FAFC", Ink = "#102030", Accent = "#0F766E" };
        using var scope = new ThemeScope(initial);
        var reactiveBuilds = 0;
        var passiveBuilds = 0;

        using var reactiveHost = new ViewHost(() =>
        {
            reactiveBuilds++;
            var current = scope.Effective;
            return VStack(
                Text("Status").Foreground(current.Status.Success),
                TextField(new State<string>("hello"))
            ).Background(current.Canvas);
        });
        using var chromeHost = new ViewHost(() =>
        {
            passiveBuilds++;
            return VStack(Button("Action", () => { }));
        });
        chromeHost.Resources[typeof(ScrollBar)] = null!;

        scope.Attach(reactiveHost);
        scope.Attach(chromeHost, includeNativeChrome: true);
        TestVisualTree.Layout(reactiveHost);
        TestVisualTree.Layout(chromeHost);
        Assert.AreEqual(1, reactiveBuilds);
        Assert.AreEqual(1, passiveBuilds);
        var editor = TestVisualTree.Find<TextBox>(reactiveHost).Single();
        var button = TestVisualTree.Find<Button>(chromeHost).Single();
        Assert.IsInstanceOfType<Style>(chromeHost.Resources[typeof(ScrollBar)]);
        Assert.AreEqual(Color.FromRgb(0xF8, 0xFA, 0xFC), ((SolidColorBrush)editor.Background).Color);

        var dark = initial with { Canvas = "#10141B", Surface = "#1E293B", Ink = "#E2E8F0", Status = initial.Status with { Success = "#22C55E" } };
        scope.Theme = dark;
        TestVisualTree.Layout(reactiveHost);
        TestVisualTree.Layout(chromeHost);
        Assert.AreEqual(2, reactiveBuilds, "Reactive host must coalesce style refresh and Effective invalidation into one build.");
        Assert.AreEqual(2, passiveBuilds);
        Assert.AreSame(editor, TestVisualTree.Find<TextBox>(reactiveHost).Single());
        Assert.AreSame(button, TestVisualTree.Find<Button>(chromeHost).Single());
        Assert.AreEqual(Color.FromRgb(0x1E, 0x29, 0x3B), ((SolidColorBrush)editor.Background).Color);
        Assert.AreEqual(Color.FromRgb(0x1E, 0x29, 0x3B), ((SolidColorBrush)button.Background).Color);
        var label = TestVisualTree.Find<TextBlock>(reactiveHost).First();
        Assert.AreEqual(Color.FromRgb(0x22, 0xC5, 0x5E), ((SolidColorBrush)TextElement.GetForeground(label)).Color);

        scope.RefreshContrast(true);
        TestVisualTree.Layout(reactiveHost);
        TestVisualTree.Layout(chromeHost);
        Assert.IsTrue(scope.IsHighContrast);
        Assert.AreEqual(3, reactiveBuilds);
        Assert.AreEqual(SystemColors.WindowColor, ((SolidColorBrush)editor.Background).Color);
        Assert.AreEqual(SystemColors.WindowTextColor, ((SolidColorBrush)TextElement.GetForeground(label)).Color);
        Assert.AreEqual(SystemColors.WindowColor, ((SolidColorBrush)button.Background).Color);

        scope.RefreshContrast(false);
        TestVisualTree.Layout(reactiveHost);
        Assert.IsFalse(scope.IsHighContrast);
        Assert.AreEqual(4, reactiveBuilds);
        Assert.AreEqual(Color.FromRgb(0x1E, 0x29, 0x3B), ((SolidColorBrush)editor.Background).Color);
        Assert.AreEqual(Color.FromRgb(0x22, 0xC5, 0x5E), ((SolidColorBrush)TextElement.GetForeground(label)).Color);
    });

    [TestMethod]
    public void ThemeScopeRejectsInvalidThemesBeforeMutatingStateAndStopsAfterDetachOrDispose() => StaTestRunner.Run(() =>
    {
        var initial = new ThemeTokens { Surface = "#ABCDEF" };
        using var scope = new ThemeScope(initial);
        var panel = new StackPanel();
        var button = new Button { Content = "Item" };
        panel.Children.Add(button);
        scope.Attach(panel);
        TestVisualTree.Layout(panel);

        Assert.ThrowsException<ArgumentNullException>(() => scope.Theme = null!);
        Assert.ThrowsException<FormatException>(() => scope.Theme = initial with { Ink = "bad-color" });
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => scope.Theme = initial with { ControlPadding = -1 });
        Assert.AreEqual(initial, scope.Theme);
        Assert.AreEqual(Color.FromRgb(0xAB, 0xCD, 0xEF), ((SolidColorBrush)button.Background).Color);

        scope.Detach(panel);
        scope.Theme = initial with { Surface = "#112233" };
        TestVisualTree.Layout(panel);
        Assert.AreEqual(Color.FromRgb(0xAB, 0xCD, 0xEF), ((SolidColorBrush)button.Background).Color);

        scope.Dispose();
        Assert.ThrowsException<ObjectDisposedException>(() => scope.Theme = initial);
        Assert.ThrowsException<ObjectDisposedException>(() => scope.Attach(panel));
        scope.Detach(panel);
    });

    [TestMethod]
    public void ThemeScopeDoesNotRootReleasedHostsAndCollectsWithoutExplicitDispose() => StaTestRunner.Run(() =>
    {
        using var liveScope = new ThemeScope(new ThemeTokens());
        var hostRef = AttachAndReleaseHost(liveScope);
        var scopeRef = CreateAndReleaseScope();
        for (var i = 0; i < 4 && (hostRef.IsAlive || scopeRef.IsAlive); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Assert.IsFalse(hostRef.IsAlive, "Live ThemeScope must not keep detached/unreferenced hosts alive.");
        Assert.IsFalse(scopeRef.IsAlive, "Static system listeners must not root an unreferenced ThemeScope.");
    });

    [TestMethod]
    public void ThemeScopeEnforcesThreadOwnership() => StaTestRunner.Run(() =>
    {
        using var scope = new ThemeScope(new ThemeTokens());
        Exception? error = null;
        var worker = new Thread(() =>
        {
            try { scope.Theme = new ThemeTokens { Surface = "#111111" }; }
            catch (Exception ex) { error = ex; }
        });
        worker.Start();
        worker.Join();
        Assert.IsInstanceOfType<InvalidOperationException>(error);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachAndReleaseHost(ThemeScope scope)
    {
        var host = new ViewHost(() => Text("transient"));
        scope.Attach(host);
        return new WeakReference(host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndReleaseScope()
    {
        var scope = new ThemeScope(new ThemeTokens());
        var panel = new StackPanel();
        scope.Attach(panel);
        return new WeakReference(scope);
    }
}
