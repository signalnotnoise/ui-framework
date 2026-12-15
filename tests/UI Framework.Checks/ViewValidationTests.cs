using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;

[TestClass]
public sealed class ViewValidationTests
{
    [TestMethod]
    public void AllDeclaredEnumValuesRemainRenderable() => StaTestRunner.Run(() =>
    {
        foreach (var kind in Enum.GetValues<ViewKind>())
        {
            var view = kind switch
            {
                ViewKind.Component => UI.Component<VirtualizationProbe>(),
                ViewKind.Icon => UI.Icon(new VectorIcon("M 0,0 L 24,24")),
                ViewKind.Platform => WpfUI.Native<System.Windows.Controls.TextBlock>(() => new()),
                ViewKind.Scroll => UI.Scroll(UI.Text("child")),
                ViewKind.Navigation => new View(kind) { Children = [UI.Text("screen").Id("screen")] },
                ViewKind.VirtualList => UI.VirtualList([UI.Text("row").Id("row")], 100),
                ViewKind.SplitPane => UI.SplitPane(UI.Text("first"), UI.Text("second"), new State<double>(100)),
                ViewKind.Progress => UI.Progress(.5),
                ViewKind.Link => UI.Link("link", () => { }),
                ViewKind.Tabs => UI.Tabs([new("Page", UI.Text("page"))], new State<int>(0)),
                _ => new View(kind)
            };
            using var host = new ViewHost(() => view);
            Assert.IsNotNull(host.Content, kind.ToString());
        }
        foreach (var alignment in Enum.GetValues<ViewAlignment>())
        {
            using var host = new ViewHost(() => UI.Text("alignment").Align(alignment, alignment));
            Assert.IsNotNull(host.Content);
        }
        foreach (var appearance in Enum.GetValues<ButtonStyleKind>())
        {
            using var host = new ViewHost(() => UI.Button("appearance", () => { }).ButtonStyle(appearance));
            Assert.IsNotNull(host.Content);
        }
        foreach (var alignment in Enum.GetValues<ContentAlignment>())
        {
            using var host = new ViewHost(() => UI.Text("content alignment").TextAlign(alignment));
            Assert.IsNotNull(host.Content);
        }
        foreach (var transition in Enum.GetValues<NavigationTransition>())
        {
            using var host = new ViewHost(() => new View(ViewKind.Navigation)
            {
                Children = [UI.Text("screen").Id("screen")], Transition = transition
            });
            Assert.IsNotNull(host.Content);
        }
        foreach (var target in Enum.GetValues<SplitPaneTarget>())
        {
            using var host = new ViewHost(() => UI.SplitPane(UI.Text("first"), UI.Text("second"), new State<double>(100)).SplitSizedPane(target));
            Assert.IsNotNull(host.Content);
        }
        foreach (var weight in Enum.GetValues<FontWeightKind>())
        {
            using var host = new ViewHost(() => UI.Text("weight").FontWeight(weight));
            Assert.IsNotNull(host.Content);
        }
    });

    [TestMethod]
    public void UnknownEnumsInNestedViewsPreserveTheRetainedTree() => StaTestRunner.Run(() =>
    {
        var view = UI.VStack(UI.Text("stable"));
        using var host = new ViewHost(() => view);
        var original = host.Content;
        foreach (var value in new[] { -1, int.MinValue, int.MaxValue, 999 })
        {
            View[] invalid =
            [
                UI.Text("invalid") with { Kind = (ViewKind)value },
                UI.Text("invalid") with { Horizontal = (ViewAlignment)value },
                UI.Text("invalid") with { Vertical = (ViewAlignment)value },
                UI.Text("invalid") with { ButtonAppearance = (ButtonStyleKind)value },
                UI.Text("invalid") with { TextAlignment = (ContentAlignment)value },
                UI.Text("invalid") with { Transition = (NavigationTransition)value },
                UI.Text("invalid") with { TextWeight = (FontWeightKind)value },
                UI.SplitPane(UI.Text("a"), UI.Text("b"), new State<double>(100)) with
                {
                    SplitLayout = new(100, _ => { }, () => 100) { SizedPane = (SplitPaneTarget)value }
                }
            ];
            foreach (var child in invalid)
            {
                view = UI.VStack(child);
                Assert.ThrowsException<InvalidOperationException>(host.Refresh);
                Assert.AreSame(original, host.Content);
            }
        }
    });

    [TestMethod]
    public void MalformedDescriptionsFailBeforeMutatingRetainedTree() => StaTestRunner.Run(() =>
    {
        var view = UI.Text("stable");
        using var host = new ViewHost(() => view);
        var original = host.Content;
        var sharedHandle = new FocusHandle();
        View[] invalid =
        [
            view with { Gap = -1 }, view with { Inset = double.NaN },
            view with { DesiredWidth = double.PositiveInfinity }, view with { TextSize = 0 },
            view with { Kind = (ViewKind)999 }, view with { Kind = (ViewKind)Enum.GetValues<ViewKind>().Length },
            view with { Horizontal = (ViewAlignment)4 }, view with { Vertical = (ViewAlignment)4 },
            view with { ButtonAppearance = (ButtonStyleKind)Enum.GetValues<ButtonStyleKind>().Length }, view with { Transition = (NavigationTransition)2 },
            view with { Children = null! },
            view with { Children = [null!] }, view with { ComponentType = typeof(ThrowOnMounted) },
            view with { PlatformContent = new object() },
            new(ViewKind.AdaptiveGrid) { MinimumColumnWidth = 0 },
            new(ViewKind.AdaptiveGrid) { MinimumColumnWidth = double.NaN },
            new(ViewKind.TextEditor) { MaximumLength = -1 },
            new(ViewKind.TextEditor) { UndoHistoryLimit = -1 },
            UI.Box() with { Children = [UI.Text("illegal")] },
            view with { FrameBorder = new BorderSpec(" ") },
            view with { FrameBorder = new BorderSpec("#123456", -1) },
            view with { FrameBorder = new BorderSpec("#123456", double.NaN) },
            UI.Text("not button") with { IsCompact = true },
            UI.Text("not button") with { Selected = true },
            UI.TextEditor(new State<string>("")) with { Submit = () => { } },
            UI.PasswordField(new State<string>("")) with { Submit = () => { } },
            view with { Submit = () => { } },
            view with { PlaceholderText = "bad" },
            view with { TextWeight = (FontWeightKind)99 },
            view with { TextFontFamily = " " },
            UI.Button("a", () => { }) with { SingleLineText = true },
            UI.SplitPane(UI.Text("a"), UI.Text("b"), new State<double>(100)) with
            {
                SplitLayout = new(100, _ => { }, () => 100, FirstCollapsed: true) { SecondCollapsed = true }
            },
            UI.SplitPane(UI.Text("a"), UI.Text("b"), new State<double>(100)) with
            {
                SplitLayout = new(100, _ => { }, () => 100) { SizedPane = (SplitPaneTarget)99 }
            },
            UI.VStack(UI.TextField(new State<string>("")).Focus(sharedHandle), UI.Button("go", () => { }).Focus(sharedHandle))
        ];
        Assert.ThrowsException<InvalidOperationException>(() => UI.Text("a").Compact());
        Assert.ThrowsException<InvalidOperationException>(() => UI.Text("a").IsSelected());
        Assert.ThrowsException<InvalidOperationException>(() => UI.Text("a").CollapseSecond());
        Assert.ThrowsException<InvalidOperationException>(() => UI.Text("a").SplitSizedPane(SplitPaneTarget.Second));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => UI.SplitPane(UI.Text("a"), UI.Text("b"), new State<double>(100)).SplitSizedPane((SplitPaneTarget)99));
        foreach (var malformed in invalid)
        {
            view = malformed;
            Assert.ThrowsException<InvalidOperationException>(host.Refresh);
            Assert.AreSame(original, host.Content);
        }
        view = UI.Text("recovered");
        host.Refresh();
        TestVisualTree.Layout(host);
        Assert.AreEqual("recovered", TestVisualTree.Find<System.Windows.Controls.TextBlock>(host).Single().Text);
    });

    [TestMethod]
    public void ClearingSparseViewMetadataRestoresRecordEqualityAndPreservesCombinedModifiers()
    {
        var handle = new FocusHandle();
        var baseline = UI.Button("Save", () => { });
        var decorated = baseline.Border("#112233", 2).Compact().IsSelected().Focus(handle).Tooltip("Save file");
        Assert.AreNotEqual(baseline, decorated);
        Assert.AreEqual(new BorderSpec("#112233", 2), decorated.FrameBorder);
        Assert.IsTrue(decorated.IsCompact);
        Assert.IsTrue(decorated.Selected);
        Assert.AreSame(handle, decorated.FocusTarget);
        Assert.AreEqual("Save file", decorated.TooltipText);

        var combined = baseline with { IsCompact = true, Selected = true, TooltipText = "Hint" };
        Assert.IsTrue(combined.IsCompact);
        Assert.IsTrue(combined.Selected);
        Assert.AreEqual("Hint", combined.TooltipText);

        var cleared = decorated.Border(null).Compact(false).IsSelected(false).Focus(null).Tooltip(null);
        Assert.AreEqual(baseline, cleared);
        Assert.AreEqual(baseline.GetHashCode(), cleared.GetHashCode());

        var field = UI.TextField(new State<string>("query"));
        var clearedSubmit = field.OnSubmit(() => { }).OnSubmit(null);
        Assert.AreEqual(field, clearedSubmit);
        Assert.AreEqual(field.GetHashCode(), clearedSubmit.GetHashCode());

        var clearedTypography = UI.Text("label").FontWeight(FontWeightKind.Bold).Monospace().SingleLine()
            .FontWeight(null).FontFamily(null).SingleLine(false);
        Assert.AreEqual(UI.Text("label"), clearedTypography);
        Assert.AreEqual(UI.Text("label").GetHashCode(), clearedTypography.GetHashCode());

        var clearedPlaceholder = field.Placeholder("Search").Placeholder(null);
        Assert.AreEqual(field, clearedPlaceholder);
        Assert.AreEqual(field.GetHashCode(), clearedPlaceholder.GetHashCode());
    }
}
