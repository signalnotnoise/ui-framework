using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

namespace UI_Framework.Checks;

[TestClass]
public sealed class FocusAndScrollTests
{
    [TestMethod]
    public void FocusHandleFocusesAndSelectsAcrossControlsAndTransfersBetweenViews() => StaTestRunner.Run(() =>
    {
        var query = new State<string>("search query");
        var notes = new State<string>("multiline note");
        var secret = new State<string>("hunter2");
        var queryHandle = new FocusHandle();
        var editorHandle = new FocusHandle();
        var passwordHandle = new FocusHandle();
        var buttonHandle = new FocusHandle();
        var linkHandle = new FocusHandle();
        var nativeHandle = new FocusHandle();
        var movableHandle = new FocusHandle();
        var moveToSecond = false;
        var dropHandle = false;
        var nativeBox = new TextBox { Text = "native text" };

        using var host = new ViewHost(() => VStack(
            TextField(query).Focus(dropHandle ? null : queryHandle),
            TextEditor(notes).Height(80).Focus(editorHandle),
            PasswordField(secret).Focus(passwordHandle),
            Button("Run", () => { }).Focus(buttonHandle),
            Link("Open", () => { }).Focus(linkHandle),
            WpfUI.Native(() => nativeBox).Focus(nativeHandle),
            Button("First", () => { }).Focus(moveToSecond ? null : movableHandle),
            Button("Second", () => { }).Focus(moveToSecond ? movableHandle : null)
        ));

        var window = new Window { Content = host, Width = 400, Height = 500, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            window.Show();
            window.Activate();
            TestVisualTree.Layout(host);

            var boxes = TestVisualTree.Find<TextBox>(host).Where(b => !ReferenceEquals(b, nativeBox)).ToArray();
            var fieldBox = boxes[0];
            var editorBox = boxes[1];
            var passwordBox = TestVisualTree.Find<PasswordBox>(host).Single();
            var buttons = TestVisualTree.Find<Button>(host).ToArray();
            var link = TestVisualTree.Find<LinkElement>(host).Single();

            queryHandle.RequestFocus(selectAll: true);
            Assert.AreSame(fieldBox, Keyboard.FocusedElement);
            Assert.AreEqual("search query", fieldBox.SelectedText);

            editorHandle.RequestFocus(selectAll: true);
            Assert.AreSame(editorBox, Keyboard.FocusedElement);
            Assert.AreEqual("multiline note", editorBox.SelectedText);

            passwordHandle.RequestFocus(selectAll: true);
            Assert.AreSame(passwordBox, Keyboard.FocusedElement);

            buttonHandle.RequestFocus();
            Assert.AreSame(buttons[0], Keyboard.FocusedElement);

            linkHandle.RequestFocus();
            Assert.AreSame(link.Link, Keyboard.FocusedElement);

            nativeHandle.RequestFocus(selectAll: true);
            Assert.AreSame(nativeBox, Keyboard.FocusedElement);
            Assert.AreEqual("native text", nativeBox.SelectedText);

            movableHandle.RequestFocus();
            Assert.AreSame(buttons[1], Keyboard.FocusedElement);

            moveToSecond = true;
            host.Refresh();
            TestVisualTree.Layout(host);
            movableHandle.RequestFocus();
            Assert.AreSame(buttons[2], Keyboard.FocusedElement);

            buttonHandle.RequestFocus();
            Assert.AreSame(buttons[0], Keyboard.FocusedElement);
            dropHandle = true;
            host.Refresh();
            queryHandle.RequestFocus(selectAll: true);
            Assert.AreSame(buttons[0], Keyboard.FocusedElement, "Clearing Focus(null) must detach the handle.");
        }
        finally
        {
            window.Close();
        }
    });

    [TestMethod]
    public void FocusHandleDeliversDeferredLoadRequestsAndCancelsWithClearPending() => StaTestRunner.Run(() =>
    {
        var preMountHandle = new FocusHandle();
        preMountHandle.RequestFocus(selectAll: true);

        var unloadedHandle = new FocusHandle();
        var cancelledHandle = new FocusHandle();
        cancelledHandle.RequestFocus();
        cancelledHandle.ClearPending();

        var attachedCancelledHandle = new FocusHandle();
        using var host = new ViewHost(() => VStack(
            TextField(new State<string>("pre-mount")).Focus(preMountHandle),
            TextField(new State<string>("cancelled")).Focus(cancelledHandle),
            Button("Later", () => { }).Focus(attachedCancelledHandle)
        ));
        attachedCancelledHandle.RequestFocus();
        attachedCancelledHandle.ClearPending();

        using var host2 = new ViewHost(() => TextField(new State<string>("unloaded")).Focus(unloadedHandle));
        unloadedHandle.RequestFocus(selectAll: true);

        var window1 = new Window { Content = host, Width = 300, Height = 200, Left = -10000, Top = -10000, ShowInTaskbar = false };
        var window2 = new Window { Content = host2, Width = 300, Height = 200, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            window1.Show();
            window1.Activate();
            TestVisualTree.Layout(host);
            var boxes1 = TestVisualTree.Find<TextBox>(host).ToArray();
            Assert.AreSame(boxes1[0], Keyboard.FocusedElement);
            Assert.AreEqual("pre-mount", boxes1[0].SelectedText);

            window2.Show();
            window2.Activate();
            TestVisualTree.Layout(host2);
            var box2 = TestVisualTree.Find<TextBox>(host2).Single();
            Assert.AreSame(box2, Keyboard.FocusedElement);
            Assert.AreEqual("unloaded", box2.SelectedText);
        }
        finally
        {
            window1.Close();
            window2.Close();
        }
    });

    [TestMethod]
    public void FocusHandleEnforcesThreadAffinityAndDoesNotRootDisposedHosts() => StaTestRunner.Run(() =>
    {
        var handle = new FocusHandle();
        Exception? workerError = null;
        var worker = new Thread(() =>
        {
            try { handle.RequestFocus(); }
            catch (Exception ex) { workerError = ex; }
        });
        worker.Start();
        worker.Join();
        Assert.IsInstanceOfType<InvalidOperationException>(workerError);

        var refs = CreateAndDisposeFocusedHost(handle);
        for (var i = 0; i < 4 && refs.Any(r => r.IsAlive); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Assert.IsFalse(refs[0].IsAlive, "Live FocusHandle must not retain disposed ViewHost.");
        Assert.IsFalse(refs[1].IsAlive, "Live FocusHandle must not retain disposed TextBox.");
    });

    [TestMethod]
    public void ScrollDisablesHorizontalScrollingSoPickersAndWrappingTextStayBounded() => StaTestRunner.Run(() =>
    {
        var selected = new State<int>(0);
        var options = new[]
        {
            "First option with an intentionally long descriptive label to test finite horizontal measurement",
            "Second long option"
        };
        var longText = string.Join(" ", Enumerable.Repeat("Vertical scroll viewport wraps long content cleanly.", 12));
        using var host = new ViewHost(() => Scroll(VStack(
            Picker(options, selected),
            Text(longText)
        ).Spacing(12)).Width(320).Height(200));

        host.Measure(new Size(320, 200));
        host.Arrange(new Rect(0, 0, 320, 200));
        host.UpdateLayout();

        var scroll = TestVisualTree.Find<ScrollViewer>(host).Single();
        var picker = TestVisualTree.Find<ComboBox>(host).Single();
        var text = TestVisualTree.Find<TextBlock>(host).Single(t => t.Text.StartsWith("Vertical scroll viewport", StringComparison.Ordinal));

        Assert.AreEqual(ScrollBarVisibility.Disabled, scroll.HorizontalScrollBarVisibility);
        Assert.AreEqual(ScrollBarVisibility.Auto, scroll.VerticalScrollBarVisibility);
        Assert.IsTrue(picker.ActualWidth <= 320.01);
        Assert.IsTrue(text.ActualWidth <= 320.01);
        Assert.IsTrue(text.ActualHeight > text.FontSize * 2);

        scroll.ScrollToEnd();
        host.UpdateLayout();
        Assert.IsTrue(scroll.VerticalOffset > 0);
        Assert.AreEqual(0d, scroll.HorizontalOffset, 0.01);

        selected.Value = 1;
        TestVisualTree.Flush();
        Assert.AreSame(picker, TestVisualTree.Find<ComboBox>(host).Single());
        Assert.AreEqual(1, picker.SelectedIndex);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateAndDisposeFocusedHost(FocusHandle handle)
    {
        var host = new ViewHost(() => TextField(new State<string>("focus target")).Focus(handle));
        var box = (TextBox)((Border)host.Content).Child;
        host.Dispose();
        return [new WeakReference(host), new WeakReference(box)];
    }
}
