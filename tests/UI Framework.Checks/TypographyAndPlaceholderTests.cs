using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class TypographyAndPlaceholderTests
{
    [TestMethod]
    public void PlaceholderTracksEmptyStateThemeBrushesHelpTextAndFocusAcrossInputs() => StaTestRunner.Run(() =>
    {
        var query = new State<string>("");
        var notes = new State<string>("");
        var secret = new State<string>("");
        var fieldPlaceholder = new State<string?>("Search queries...");
        var dark = new ThemeTokens { Surface = "#141A20", Ink = "#F0F4F8", Muted = "#8BA0B0" };
        var scope = new ThemeScope(dark);
        try
        {
            using var host = new ViewHost(() => VStack(
                TextField(query).Placeholder(fieldPlaceholder.Value).AccessibilityLabel("Search box"),
                TextEditor(notes).Placeholder("Add notes...").Height(80),
                PasswordField(secret).Placeholder("Enter token")
            ).Spacing(8));
            scope.Attach(host);

            var window = new Window { Content = host, Width = 440, Height = 320, Left = -10000, Top = -10000, ShowInTaskbar = false };
            try
            {
                window.Show();
                TestVisualTree.Layout(host);

                var boxes = TestVisualTree.Find<TextBox>(host).ToArray();
                var field = boxes[0];
                var editor = boxes[1];
                var password = TestVisualTree.Find<PasswordBox>(host).Single();

                var fieldHint = FindHint(field, "Search queries...");
                var editorHint = FindHint(editor, "Add notes...");
                var passwordHint = FindHint(password, "Enter token");

                Assert.AreEqual(Visibility.Visible, fieldHint.Visibility);
                Assert.AreEqual(Visibility.Visible, editorHint.Visibility);
                Assert.AreEqual(Visibility.Visible, passwordHint.Visibility);
                AssertColor(dark.Muted, fieldHint.Foreground);
                Assert.AreEqual("Search box", AutomationProperties.GetName(field));
                Assert.AreEqual("Search queries...", AutomationProperties.GetHelpText(field));
                Assert.AreEqual("Add notes...", AutomationProperties.GetHelpText(editor));
                Assert.AreEqual("Enter token", AutomationProperties.GetHelpText(password));

                Assert.IsTrue(field.Focus());
                field.Text = "typed";
                Assert.AreEqual("typed", query.Value);
                Assert.AreEqual(Visibility.Collapsed, fieldHint.Visibility);

                query.Value = "";
                TestVisualTree.Flush();
                Assert.AreEqual(Visibility.Visible, fieldHint.Visibility);

                notes.Value = "line 1";
                password.Password = "secret";
                TestVisualTree.Flush();
                Assert.AreEqual(Visibility.Collapsed, editorHint.Visibility);
                Assert.AreEqual(Visibility.Collapsed, passwordHint.Visibility);

                password.Password = "";
                Assert.AreEqual(Visibility.Visible, passwordHint.Visibility);

                scope.Theme = ThemeStyles.WithSystemHighContrast(dark, highContrast: true);
                TestVisualTree.Flush();
                AssertColor(scope.Theme.Muted, fieldHint.Foreground);

                Assert.IsTrue(field.Focus());
                fieldPlaceholder.Value = null;
                TestVisualTree.Flush();
                Assert.AreSame(field, Keyboard.FocusedElement);
                Assert.AreEqual(Visibility.Collapsed, fieldHint.Visibility);
                Assert.IsTrue(string.IsNullOrEmpty(AutomationProperties.GetHelpText(field)));

                using var unthemed = new ViewHost(() => TextField(new State<string>("")).Placeholder("Fallback"));
                TestVisualTree.Layout(unthemed);
                var unthemedHint = FindHint(TestVisualTree.Find<TextBox>(unthemed).Single(), "Fallback");
                Assert.AreEqual(SystemColors.GrayTextColor, ((SolidColorBrush)unthemedHint.Foreground).Color);
            }
            finally
            {
                window.Close();
            }

            var refs = CreateAndDisposePlaceholderHost();
            for (var i = 0; i < 4 && refs.Any(r => r.IsAlive); i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
            Assert.IsFalse(refs[0].IsAlive, "Disposed ViewHost with Placeholder must collect.");
            Assert.IsFalse(refs[1].IsAlive, "Disposed TextBox with Placeholder must collect.");
        }
        finally
        {
            scope.Dispose();
        }
    });

    [TestMethod]
    public void TypographyModifiersApplyFontWeightFontFamilyMonospaceAndSingleLine() => StaTestRunner.Run(() =>
    {
        var weight = new State<FontWeightKind?>(FontWeightKind.SemiBold);
        var family = new State<string?>("Georgia");
        var mono = new State<bool>(false);
        var singleLine = new State<bool>(true);

        using var host = new ViewHost(() =>
        {
            var body = Text("Very long single line heading that should truncate with an ellipsis")
                .FontWeight(weight.Value)
                .FontFamily(mono.Value ? null : family.Value)
                .SingleLine(singleLine.Value)
                .Width(120);
            if (mono.Value) body = body.Monospace();
            var link = Link("https://example.invalid/very/long/path", () => { }).SingleLine(singleLine.Value).Width(120);
            var container = VStack(Text("Inherited line"), Text("Override regular").FontWeight(FontWeightKind.Regular)).FontWeight(FontWeightKind.Bold).FontFamily("Consolas");
            return VStack(body, link, container);
        });
        TestVisualTree.Layout(host);

        var texts = TestVisualTree.Find<TextBlock>(host).ToArray();
        var bodyText = texts[0];
        var linkText = TestVisualTree.Find<LinkElement>(host).Single();
        var inheritedText = texts[^2];
        var overrideRegularText = texts[^1];

        Assert.AreEqual(FontWeights.SemiBold, bodyText.FontWeight);
        Assert.AreEqual("Georgia", bodyText.FontFamily.Source);
        Assert.AreEqual(TextWrapping.NoWrap, bodyText.TextWrapping);
        Assert.AreEqual(TextTrimming.CharacterEllipsis, bodyText.TextTrimming);
        Assert.AreEqual(TextWrapping.NoWrap, linkText.TextWrapping);
        Assert.AreEqual(TextTrimming.CharacterEllipsis, linkText.TextTrimming);
        Assert.AreEqual(FontWeights.Bold, TextElement.GetFontWeight(inheritedText));
        Assert.AreEqual(FontWeights.Normal, overrideRegularText.FontWeight);
        Assert.AreEqual("Consolas", TextElement.GetFontFamily(inheritedText).Source);
        Assert.AreEqual("Consolas", TextElement.GetFontFamily(overrideRegularText).Source);

        weight.Value = null;
        mono.Value = true;
        singleLine.Value = false;
        TestVisualTree.Flush();
        Assert.AreEqual(FontWeights.Normal, bodyText.FontWeight);
        Assert.AreEqual(TypographyTokens.MonospaceFontFamily, bodyText.FontFamily.Source);
        Assert.AreEqual(TextWrapping.Wrap, bodyText.TextWrapping);
        Assert.AreEqual(TextTrimming.None, bodyText.TextTrimming);
        Assert.AreEqual(TextWrapping.Wrap, linkText.TextWrapping);
        Assert.AreEqual(TextTrimming.None, linkText.TextTrimming);

        Assert.ThrowsException<InvalidOperationException>(() => Text("a").Placeholder("bad"));
        Assert.ThrowsException<InvalidOperationException>(() => Button("a", () => { }).Placeholder("bad"));
        Assert.ThrowsException<InvalidOperationException>(() => Button("a", () => { }).SingleLine());
        Assert.ThrowsException<InvalidOperationException>(() => TextField(new State<string>("")).SingleLine());
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Text("a").FontWeight((FontWeightKind)99));
        Assert.ThrowsException<ArgumentException>(() => Text("a").FontFamily(" "));
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateAndDisposePlaceholderHost()
    {
        var host = new ViewHost(() => TextField(new State<string>("")).Placeholder("Collect me"));
        var grid = (Grid)((Border)host.Content).Child;
        var box = grid.Children.OfType<TextBox>().Single();
        host.Dispose();
        return [new WeakReference(host), new WeakReference(box)];
    }

    private static TextBlock FindHint(DependencyObject control, string expected) =>
        TestVisualTree.Find<TextBlock>(VisualTreeHelper.GetParent(control)).Single(text => text.Text == expected);

    private static void AssertColor(string expectedHex, Brush actual)
    {
        Assert.IsInstanceOfType<SolidColorBrush>(actual);
        Assert.AreEqual((Color)ColorConverter.ConvertFromString(expectedHex), ((SolidColorBrush)actual).Color);
    }
}
