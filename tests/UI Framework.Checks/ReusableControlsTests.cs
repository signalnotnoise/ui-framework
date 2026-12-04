using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class ReusableControlsTests
{
    [TestMethod]
    public void ProgressShowsDeterminateAndIndeterminateStates() => StaTestRunner.Run(() =>
    {
        View view = Progress(30, 200);
        using var host = new ViewHost(() => view);
        TestVisualTree.Layout(host);
        var progress = TestVisualTree.Find<ProgressBar>(host).Single();
        Assert.AreEqual(0d, progress.Minimum);
        Assert.AreEqual(200d, progress.Maximum);
        Assert.AreEqual(30d, progress.Value);
        Assert.IsFalse(progress.IsIndeterminate);
        var range = (IRangeValueProvider)UIElementAutomationPeer.CreatePeerForElement(progress)!
            .GetPattern(PatternInterface.RangeValue)!;
        Assert.AreEqual(30d, range.Value);
        Assert.AreEqual(200d, range.Maximum);
        view = ProgressIndeterminate();
        host.Refresh();
        progress = TestVisualTree.Find<ProgressBar>(host).Single();
        Assert.IsTrue(progress.IsIndeterminate);
        view = Progress(1);
        host.Refresh();
        progress = TestVisualTree.Find<ProgressBar>(host).Single();
        Assert.AreEqual(1d, progress.Maximum);
        Assert.AreEqual(1d, progress.Value);
    });

    [TestMethod]
    public void ProgressRejectsInvalidValues() => StaTestRunner.Run(() =>
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Progress(-1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Progress(2, 1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Progress(double.NaN));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Progress(0, 0));
        View view = Progress(.5);
        using var host = new ViewHost(() => view);
        var content = host.Content;
        view = Progress(.5) with { Progress = new(2, 1) };
        Assert.ThrowsException<InvalidOperationException>(host.Refresh);
        Assert.AreSame(content, host.Content);
        view = Text("not progress") with { Progress = new(.5) };
        Assert.ThrowsException<InvalidOperationException>(host.Refresh);
    });

    [TestMethod]
    public void LinkInvokesClickAndUpdatesText() => StaTestRunner.Run(() =>
    {
        var clicks = 0;
        var label = "Open details";
        using var host = new ViewHost(() => Link(label, () => clicks++));
        TestVisualTree.Layout(host);
        var link = TestVisualTree.Find<LinkElement>(host).Single().Link;
        Assert.AreEqual(label, ((Run)link.Inlines.FirstInline).Text);
        var invoke = (IInvokeProvider)new HyperlinkAutomationPeer(link).GetPattern(PatternInterface.Invoke)!;
        invoke.Invoke();
        Assert.AreEqual(1, clicks);
        label = "Open summary";
        host.Refresh();
        var refreshed = TestVisualTree.Find<LinkElement>(host).Single();
        Assert.AreSame(link, refreshed.Link);
        Assert.AreEqual(label, ((Run)refreshed.Link.Inlines.FirstInline).Text);
    });

    [TestMethod]
    public void TabsBindSelectionRetainPagesAndUpdateTitles() => StaTestRunner.Run(() =>
    {
        var selected = new State<int>(0);
        var titles = new[] { "First", "Second" };
        var includeThird = false;
        using var host = new ViewHost(() =>
        {
            List<TabPage> pages = [new(titles[0], Text("First page").Id("first")), new(titles[1], Text("Second page").Id("second"))];
            if (includeThird) pages.Add(new("Third", Text("Third page").Id("third")));
            return Tabs(pages, selected);
        });
        TestVisualTree.Layout(host);
        var tabs = TestVisualTree.Find<TabControl>(host).Single();
        Assert.AreEqual(2, tabs.Items.Count);
        Assert.AreEqual("First", (string)((TabItem)tabs.Items[0]).Header);
        Assert.AreEqual(0, tabs.SelectedIndex);
        var firstPage = ((TabItem)tabs.Items[0]).Content;
        tabs.SelectedIndex = 1;
        Assert.AreEqual(1, selected.Value);
        titles = ["Overview", "Details"];
        includeThird = true;
        host.Refresh(); TestVisualTree.Layout(host);
        Assert.AreEqual(3, tabs.Items.Count);
        Assert.AreEqual("Overview", (string)((TabItem)tabs.Items[0]).Header);
        Assert.AreSame(firstPage, ((TabItem)tabs.Items[0]).Content);
        Assert.AreEqual(1, tabs.SelectedIndex);
        selected.Value = -1;
        host.Refresh();
        Assert.AreEqual(-1, tabs.SelectedIndex);
        includeThird = false;
        selected.Value = 0;
        host.Refresh(); TestVisualTree.Layout(host);
        Assert.AreEqual(2, tabs.Items.Count);
        Assert.AreSame(firstPage, ((TabItem)tabs.Items[0]).Content);
        Assert.AreEqual(0, tabs.SelectedIndex);
    });

    [TestMethod]
    public void ThrowingRemovedTabPageReleasesNewPagesExactlyOnce() => StaTestRunner.Run(() =>
    {
        Probe? added = null;
        ThrowingUnmountProbe? removed = null;
        Probe? removedAfter = null;
        Probe? kept = null;
        var selected = new State<int>(0);
        var includeNew = false;
        using var host = new ViewHost(() => Tabs(includeNew
            ? [new("New", Component<Probe>(probe => added = probe).Id("new")),
               new("Kept", Component<Probe>(probe => kept = probe).Id("kept"))]
            : [new("Old", Component<ThrowingUnmountProbe>(probe => removed = probe).Id("old")),
               new("Also old", Component<Probe>(probe => removedAfter = probe).Id("also-old")),
               new("Kept", Component<Probe>(probe => kept = probe).Id("kept"))], selected));
        TestVisualTree.Layout(host);
        Assert.IsNotNull(removed);
        Assert.IsNotNull(kept);
        includeNew = true;
        Exception? failure = null;
        try { host.Refresh(); } catch (Exception error) { failure = error; }
        Assert.IsNotNull(failure);
        Assert.AreEqual(1, removed!.Unmounts);
        Assert.AreEqual(1, removedAfter!.Unmounts);
        Assert.IsNotNull(added);
        Assert.AreEqual(1, added!.Unmounts);
        Assert.AreEqual(1, kept!.Unmounts);
    });

    [TestMethod]
    public void NestedPickerSelectionNeverInvokesOuterTabsBinding() => StaTestRunner.Run(() =>
    {
        var outerValue = 0;
        var outerSetterCalls = 0;
        var outer = new Binding<int>(() => outerValue, value => { outerSetterCalls++; outerValue = value; });
        var pickerSelection = new State<int>(0);
        using var host = new ViewHost(() => Tabs(
        [
            new("Page", Picker(["a", "b", "c"], pickerSelection)),
            new("Other", Text("other"))
        ], outer));
        TestVisualTree.Layout(host);
        var picker = TestVisualTree.Find<ComboBox>(host).Single();
        picker.SelectedIndex = 2;
        Assert.AreEqual(2, pickerSelection.Value);
        Assert.AreEqual(0, outerSetterCalls);
        Assert.AreEqual(0, outerValue);
        var tabs = TestVisualTree.Find<TabControl>(host).Single();
        tabs.SelectedIndex = 1;
        Assert.AreEqual(1, outerSetterCalls);
        Assert.AreEqual(1, outerValue);
    });

    [TestMethod]
    public void OutOfRangeTabsSelectionSurvivesPresentationAndAllowsUserSelection() => StaTestRunner.Run(() =>
    {
        var index = new State<int>(99);
        using var host = new ViewHost(() => Tabs([new("One", Text("a")), new("Two", Text("b"))], index));
        var tabs = (TabControl)((Border)host.Content).Child;
        Assert.AreEqual(99, index.Value);
        var window = new Window { Content = host, Width = 200, Height = 150, ShowInTaskbar = false };
        try
        {
            window.Show(); window.UpdateLayout();
            window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            Assert.AreEqual(99, index.Value);
            Assert.AreEqual(-1, tabs.SelectedIndex);
            tabs.SelectedIndex = 1;
            Assert.AreEqual(1, index.Value);
        }
        finally { window.Close(); }
    });

    [TestMethod]
    public void TabsRejectsEmptyAndMismatchedDescriptions() => StaTestRunner.Run(() =>
    {
        var selected = new State<int>(0);
        Assert.ThrowsException<ArgumentException>(() => Tabs([], selected));
        View view = Tabs([new("One", Text("page"))], selected);
        using var host = new ViewHost(() => view);
        var content = host.Content;
        view = Tabs([new("One", Text("page"))], selected) with { Options = [] };
        Assert.ThrowsException<InvalidOperationException>(host.Refresh);
        Assert.AreSame(content, host.Content);
    });

    [TestMethod]
    public void OverlayStacksChildrenInOneCellWithOwnAlignment() => StaTestRunner.Run(() =>
    {
        using var host = new ViewHost(() => Overlay(
            Text("back").Width(100).Height(40).Align(ViewAlignment.Center, ViewAlignment.Center),
            Text("front").Width(50).Height(20).Align(ViewAlignment.Start, ViewAlignment.Start)));
        TestVisualTree.Layout(host);
        var frames = TestVisualTree.Find<Border>(host)
            .Where(frame => frame.Child is TextBlock).ToArray();
        Assert.AreEqual(2, frames.Length);
        var backPoint = frames[0].TranslatePoint(new Point(0, 0), host);
        var frontPoint = frames[1].TranslatePoint(new Point(0, 0), host);
        Assert.AreEqual(200d, backPoint.X, 1);
        Assert.AreEqual(130d, backPoint.Y, 1);
        Assert.AreEqual(0d, frontPoint.X, 1);
        Assert.AreEqual(0d, frontPoint.Y, 1);
        var panel = (Grid)VisualTreeParents(frames[0]);
        Assert.AreEqual(2, panel.Children.Count);
        Assert.IsTrue(panel.Children.IndexOf(frames[1]) > panel.Children.IndexOf(frames[0]));
    });

    private static DependencyObject VisualTreeParents(DependencyObject child) =>
        System.Windows.Media.VisualTreeHelper.GetParent(child);

    [TestMethod]
    public void TextAlignControlsContentWithoutMovingFrame() => StaTestRunner.Run(() =>
    {
        View view = Text("aligned");
        using var host = new ViewHost(() => view);
        TestVisualTree.Layout(host);
        var text = TestVisualTree.Find<TextBlock>(host).Single();
        Assert.AreEqual(System.Windows.TextAlignment.Left, text.TextAlignment);
        view = Text("aligned").TextAlign(ContentAlignment.Center);
        host.Refresh();
        Assert.AreEqual(System.Windows.TextAlignment.Center, text.TextAlignment);
        view = Text("aligned").TextAlign(ContentAlignment.End);
        host.Refresh();
        Assert.AreEqual(System.Windows.TextAlignment.Right, text.TextAlignment);
        Assert.ThrowsException<InvalidOperationException>(() => Button("no", () => { }).TextAlign(ContentAlignment.Center));
    });
}
