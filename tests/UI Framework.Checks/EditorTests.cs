using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using UI_Framework;
using UI_Framework.Wpf;
using static UI_Framework.UI;

[TestClass]
public sealed class EditorTests
{
    [TestMethod]
    public void MultilineEditorNormalizesOnceAndRetainsSelectionOnUnrelatedBuilds() => StaTestRunner.Run(() =>
    {
        var text = new State<string>("one\ntwo");
        var revision = new State<int>(0);
        var writes = 0;
        var binding = new Binding<string>(() => text.Value, value => { writes++; text.Value = value.Trim(); });
        using var host = new ViewHost(() => VStack(Text(revision.Value.ToString()), TextEditor(binding).MaxLength(200).UndoLimit(5).Height(120)));
        TestVisualTree.Layout(host);
        var editor = TestVisualTree.Find<TextBox>(host).Single();
        Assert.IsTrue(editor.AcceptsReturn);
        Assert.AreEqual(TextWrapping.Wrap, editor.TextWrapping);
        Assert.AreEqual(ScrollBarVisibility.Auto, editor.VerticalScrollBarVisibility);
        Assert.AreEqual(200, editor.MaxLength);
        Assert.AreEqual(5, editor.UndoLimit);
        editor.Text = " edited\ntext ";
        TestVisualTree.Flush();
        Assert.AreEqual("edited\ntext", editor.Text);
        Assert.AreEqual(1, writes);
        editor.Select(2, 3);
        revision.Value++;
        TestVisualTree.Flush();
        Assert.AreSame(editor, TestVisualTree.Find<TextBox>(host).Single());
        Assert.AreEqual(2, editor.SelectionStart);
        Assert.AreEqual(3, editor.SelectionLength);
        text.Value = "external\nupdate";
        TestVisualTree.Flush();
        Assert.AreEqual(text.Value, editor.Text);
        Assert.AreEqual(1, writes);
        Assert.AreEqual(2, editor.SelectionStart);
        text.Value = "x";
        TestVisualTree.Flush();
        Assert.AreEqual(1, editor.SelectionStart, "External text replacement clamps the retained caret.");
        text.Value = "";
        TestVisualTree.Flush();
        Assert.AreEqual(0, editor.SelectionStart);
        Assert.AreEqual(0, editor.SelectionLength);
        Assert.AreEqual(1, writes, "Caret restoration must not write back through the binding.");
    });

    [TestMethod]
    public void ReadOnlyTranscriptStaysSelectableDisablesUndoAndNeverWritesBack() => StaTestRunner.Run(() =>
    {
        var text = new State<string>("transcript");
        var readOnly = new State<bool>(false);
        var writes = 0;
        using var host = new ViewHost(() => TextEditor(new Binding<string>(() => text.Value, value => { writes++; text.Value = value; }))
            .IsReadOnly(readOnly.Value).UndoLimit(4).MaxLength(3));
        TestVisualTree.Layout(host);
        var editor = TestVisualTree.Find<TextBox>(host).Single();
        readOnly.Value = true;
        TestVisualTree.Flush();
        Assert.IsTrue(editor.IsReadOnly);
        Assert.IsTrue(editor.IsEnabled);
        Assert.IsFalse(editor.IsUndoEnabled);
        Assert.IsFalse(editor.CanUndo);
        editor.Select(0, 5);
        Assert.AreEqual("trans", editor.SelectedText);
        editor.Text = "attempt";
        Assert.AreEqual("transcript", editor.Text);
        Assert.AreEqual(0, writes);
        text.Value = "updated transcript beyond native input limit";
        TestVisualTree.Flush();
        Assert.AreEqual(text.Value, editor.Text);
        readOnly.Value = false;
        TestVisualTree.Flush();
        Assert.IsTrue(editor.IsUndoEnabled);
        Assert.AreEqual(4, editor.UndoLimit);
    });

    [TestMethod]
    public void PasswordBindingRejectsEditsAndSwitchesSourcesWithoutFeedback() => StaTestRunner.Run(() =>
    {
        var left = new State<string>("first");
        var right = new State<string>("second");
        var useRight = new State<bool>(false);
        var writes = 0;
        var rejected = new Binding<string>(() => left.Value, _ => writes++);
        using var host = new ViewHost(() => PasswordField(useRight.Value ? right.Binding() : rejected).MaxLength(50));
        ThemeStyles.Apply(host, new ThemeTokens());
        TestVisualTree.Layout(host);
        var password = TestVisualTree.Find<PasswordBox>(host).Single();
        Assert.AreEqual("first", password.Password);
        Assert.AreEqual(50, password.MaxLength);
        Assert.IsNotNull(password.Template.FindName("PART_ContentHost", password));
        password.Password = "rejected";
        Assert.AreEqual("first", password.Password);
        Assert.AreEqual(1, writes);
        useRight.Value = true;
        TestVisualTree.Flush();
        Assert.AreSame(password, TestVisualTree.Find<PasswordBox>(host).Single());
        Assert.AreEqual("second", password.Password);
        password.Password = "accepted";
        Assert.AreEqual("accepted", right.Value);
        Assert.AreEqual("first", left.Value);
        right.Value = "external";
        TestVisualTree.Flush();
        Assert.AreEqual("external", password.Password);
        host.Dispose();
        password.Password = "after disposal";
        Assert.AreEqual("external", right.Value);
    });

    [TestMethod]
    public void PickerReadsBackRejectedValuesAndUpdatesOptionsWithoutWrites() => StaTestRunner.Run(() =>
    {
        var options = new State<string[]>(["same", "same", "third"]);
        var index = new State<int>(1);
        var reject = false;
        var writes = 0;
        var binding = new Binding<int>(() => index.Value, value => { writes++; if (!reject) index.Value = value; });
        using var host = new ViewHost(() => Picker(options.Value, binding));
        ThemeStyles.Apply(host, new ThemeTokens());
        TestVisualTree.Layout(host);
        var picker = TestVisualTree.Find<ComboBox>(host).Single();
        Assert.AreEqual(1, picker.SelectedIndex);
        picker.SelectedIndex = 2;
        Assert.AreEqual(2, index.Value);
        Assert.AreEqual(1, writes);
        reject = true;
        picker.SelectedIndex = 0;
        Assert.AreEqual(2, picker.SelectedIndex);
        Assert.AreEqual(2, writes);
        options.Value = ["only"];
        TestVisualTree.Flush();
        Assert.AreSame(picker, TestVisualTree.Find<ComboBox>(host).Single());
        Assert.AreEqual(-1, picker.SelectedIndex);
        Assert.AreEqual(2, index.Value);
        Assert.AreEqual(2, writes);
        options.Value = [];
        index.Value = -1;
        TestVisualTree.Flush();
        Assert.AreEqual(0, picker.Items.Count);
        options.Value = ["first", "second"];
        index.Value = 0;
        TestVisualTree.Flush();
        Assert.AreEqual(0, picker.SelectedIndex);
        Assert.AreEqual(2, writes);
    });

    [TestMethod]
    public void PickerUsesLatestBindingAndInheritsDisabledState() => StaTestRunner.Run(() =>
    {
        var left = new State<int>(0);
        var right = new State<int>(1);
        var useRight = new State<bool>(false);
        var enabled = new State<bool>(true);
        using var host = new ViewHost(() => Picker(["first", "second"], useRight.Value ? right : left).IsEnabled(enabled.Value));
        TestVisualTree.Layout(host);
        var picker = TestVisualTree.Find<ComboBox>(host).Single();
        useRight.Value = true;
        TestVisualTree.Flush();
        picker.SelectedIndex = -1;
        Assert.AreEqual(-1, right.Value);
        Assert.AreEqual(0, left.Value);
        enabled.Value = false;
        TestVisualTree.Flush();
        Assert.IsFalse(picker.IsEnabled);
        host.Dispose();
        picker.SelectedIndex = 0;
        Assert.AreEqual(-1, right.Value);
    });

    [TestMethod]
    public void TextModifiersRejectInvalidInputsAndPickerSnapshotsOptions()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => TextEditor(new State<string>("")).MaxLength(-1));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => TextField(new State<string>("")).UndoLimit(-1));
        Assert.ThrowsException<InvalidOperationException>(() => PasswordField(new State<string>("")).IsReadOnly(true));
        var options = new[] { "before" };
        var view = Picker(options, new State<int>(0));
        options[0] = "after";
        Assert.AreEqual("before", view.Options[0]);
    }

    [TestMethod]
    public void TextFieldOnSubmitInvokesLatestCallbackHandlesEnterAndPreservesBinding() => StaTestRunner.Run(() =>
    {
        var text = new State<string>("initial");
        var submitted = new List<string>();
        var useSecond = new State<bool>(false);
        var clear = new State<bool>(false);
        var writes = 0;
        var binding = new Binding<string>(() => text.Value, value => { writes++; text.Value = value.Trim(); });

        using var host = new ViewHost(() =>
        {
            var field = TextField(binding);
            if (!clear.Value)
                field = field.OnSubmit(useSecond.Value
                    ? () => submitted.Add("second:" + text.Value)
                    : () => submitted.Add("first:" + text.Value));
            return field;
        });
        using var source = new HwndSource(new HwndSourceParameters("TextField OnSubmit regression")
        { Width = 400, Height = 120, PositionX = -10000, PositionY = -10000, WindowStyle = unchecked((int)0x80000000) });
        source.RootVisual = host;
        TestVisualTree.Layout(host);

        var input = TestVisualTree.Find<TextBox>(host).Single();
        input.Text = "  query text  ";
        input.Select(2, 5);
        Assert.AreEqual(1, writes);
        Assert.AreEqual("query text", text.Value);

        var tab = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Tab) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(tab);
        Assert.IsFalse(tab.Handled);
        Assert.AreEqual(0, submitted.Count);

        var imeKey = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.ImeProcessed) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(imeKey);
        Assert.IsFalse(imeKey.Handled);
        Assert.AreEqual(0, submitted.Count);

        var preHandled = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent, Handled = true };
        input.RaiseEvent(preHandled);
        Assert.AreEqual(0, submitted.Count);

        var enter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(enter);
        Assert.IsTrue(enter.Handled);
        CollectionAssert.AreEqual(new[] { "first:query text" }, submitted);
        Assert.AreEqual("query text", text.Value);
        Assert.AreEqual(1, writes);

        useSecond.Value = true;
        TestVisualTree.Flush();
        Assert.AreSame(input, TestVisualTree.Find<TextBox>(host).Single());
        Assert.AreEqual(2, input.SelectionStart);
        Assert.AreEqual(5, input.SelectionLength);

        var secondEnter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(secondEnter);
        Assert.IsTrue(secondEnter.Handled);
        CollectionAssert.AreEqual(new[] { "first:query text", "second:query text" }, submitted);

        clear.Value = true;
        TestVisualTree.Flush();
        Assert.AreSame(input, TestVisualTree.Find<TextBox>(host).Single());
        var afterClear = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(afterClear);
        Assert.IsFalse(afterClear.Handled);
        Assert.AreEqual(2, submitted.Count);
    });

    [TestMethod]
    public void TextFieldOnSubmitRespectsEnabledStateReadOnlyAndDisposal() => StaTestRunner.Run(() =>
    {
        var text = new State<string>("ready");
        var directEnabled = new State<bool>(true);
        var ancestorEnabled = new State<bool>(true);
        var readOnly = new State<bool>(false);
        var includeField = new State<bool>(true);
        var submits = 0;

        using var host = new ViewHost(() => VStack(
            includeField.Value
                ? TextField(text).IsEnabled(directEnabled.Value).IsReadOnly(readOnly.Value).OnSubmit(() => submits++)
                : Text("removed")
        ).IsEnabled(ancestorEnabled.Value));
        using var source = new HwndSource(new HwndSourceParameters("TextField OnSubmit enabled/disposal regression")
        { Width = 400, Height = 120, PositionX = -10000, PositionY = -10000, WindowStyle = unchecked((int)0x80000000) });
        source.RootVisual = host;
        TestVisualTree.Layout(host);

        var input = TestVisualTree.Find<TextBox>(host).Single();

        directEnabled.Value = false;
        TestVisualTree.Flush();
        var disabledEnter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(disabledEnter);
        Assert.IsFalse(disabledEnter.Handled);
        Assert.AreEqual(0, submits);

        directEnabled.Value = true;
        ancestorEnabled.Value = false;
        TestVisualTree.Flush();
        var ancestorDisabledEnter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(ancestorDisabledEnter);
        Assert.IsFalse(ancestorDisabledEnter.Handled);
        Assert.AreEqual(0, submits);

        ancestorEnabled.Value = true;
        readOnly.Value = true;
        TestVisualTree.Flush();
        var readOnlyEnter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(readOnlyEnter);
        Assert.IsTrue(readOnlyEnter.Handled);
        Assert.AreEqual(1, submits);
        Assert.AreEqual("ready", text.Value);

        includeField.Value = false;
        TestVisualTree.Flush();
        var removedEnter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        input.RaiseEvent(removedEnter);
        Assert.IsFalse(removedEnter.Handled);
        Assert.AreEqual(1, submits);

        includeField.Value = true;
        TestVisualTree.Flush();
        var reattachedInput = TestVisualTree.Find<TextBox>(host).Single();
        host.Dispose();
        var disposedEnter = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
        reattachedInput.RaiseEvent(disposedEnter);
        Assert.IsFalse(disposedEnter.Handled);
        Assert.AreEqual(1, submits);

        var refs = CreateAndDisposeSubmittingHost();
        for (var i = 0; i < 4 && refs.Any(r => r.IsAlive); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Assert.IsFalse(refs[0].IsAlive, "Disposed ViewHost with OnSubmit must collect.");
        Assert.IsFalse(refs[1].IsAlive, "Disposed TextBox with OnSubmit must collect.");
        Assert.IsFalse(refs[2].IsAlive, "Submit target must collect after host disposal.");
    });

    [TestMethod]
    public void TextFieldOnSubmitIgnoresEnterDuringActiveImeCompositionAndSubmitsAfterCommit() => StaTestRunner.Run(() =>
    {
        var text = new State<string>("");
        var submits = 0;
        using var host = new ViewHost(() => TextField(text).OnSubmit(() => submits++));
        var window = new Window { Content = host, Width = 400, Height = 160, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            window.Show();
            window.Activate();
            TestVisualTree.Layout(host);

            var input = TestVisualTree.Find<TextBox>(host).Single();
            Assert.IsTrue(input.Focus());
            var source = PresentationSource.FromVisual(input);
            Assert.IsNotNull(source);

            var composition = new TrackedTextComposition(input);
            TextCompositionManager.StartComposition(composition);
            composition.Update("確定");

            var duringComposition = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
            input.RaiseEvent(duringComposition);
            Assert.IsFalse(duringComposition.Handled);
            Assert.AreEqual(0, submits);

            var imeDuringComposition = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.ImeProcessed) { RoutedEvent = Keyboard.KeyDownEvent };
            input.RaiseEvent(imeDuringComposition);
            Assert.IsFalse(imeDuringComposition.Handled);
            Assert.AreEqual(0, submits);

            composition.Complete();
            TestVisualTree.Flush();
            Assert.AreEqual("確定", text.Value);
            Assert.AreEqual(0, submits);

            var afterCommit = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
            input.RaiseEvent(afterCommit);
            Assert.IsTrue(afterCommit.Handled);
            Assert.AreEqual(1, submits);

            var canceledComposition = new TrackedTextComposition(input);
            TextCompositionManager.StartComposition(canceledComposition);
            canceledComposition.Update("仮");
            Keyboard.ClearFocus();
            Assert.IsTrue(input.Focus());

            var afterFocusReset = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Return) { RoutedEvent = Keyboard.KeyDownEvent };
            input.RaiseEvent(afterFocusReset);
            Assert.IsTrue(afterFocusReset.Handled);
            Assert.AreEqual(2, submits);
        }
        finally
        {
            window.Close();
        }
    });

    [TestMethod]
    public void TextEditorRejectsOnSubmitAndPreservesMultilineNewlines() => StaTestRunner.Run(() =>
    {
        var editorState = new State<string>("line one");
        var fieldState = new State<string>("single");
        Assert.ThrowsException<InvalidOperationException>(() => TextEditor(editorState).OnSubmit(() => { }));
        Assert.ThrowsException<InvalidOperationException>(() => PasswordField(new State<string>("")).OnSubmit(() => { }));
        Assert.ThrowsException<InvalidOperationException>(() => Text("hello").OnSubmit(() => { }));
        Assert.ThrowsException<InvalidOperationException>(() => Button("go", () => { }).OnSubmit(() => { }));

        using var host = new ViewHost(() => VStack(
            TextEditor(editorState).Height(120),
            TextField(fieldState)
        ));
        var window = new Window { Content = host, Width = 400, Height = 240, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            window.Show();
            TestVisualTree.Layout(host);
            var boxes = TestVisualTree.Find<TextBox>(host).ToArray();
            var editor = boxes[0];
            var field = boxes[1];
            Assert.IsTrue(editor.AcceptsReturn);
            Assert.IsFalse(field.AcceptsReturn);

            editor.Focus();
            editor.CaretIndex = editor.Text.Length;
            EditingCommands.EnterParagraphBreak.Execute(null, editor);
            TestVisualTree.Flush();
            Assert.IsTrue(editorState.Value.Contains('\n'));

            field.Focus();
            field.CaretIndex = field.Text.Length;
            EditingCommands.EnterParagraphBreak.Execute(null, field);
            TestVisualTree.Flush();
            Assert.AreEqual("single", fieldState.Value);
        }
        finally
        {
            window.Close();
        }
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateAndDisposeSubmittingHost()
    {
        var target = new State<int>(0);
        var host = new ViewHost(() => TextField(new State<string>("search")).OnSubmit(() => target.Value++));
        var input = (TextBox)((Border)host.Content).Child;
        host.Dispose();
        return [new WeakReference(host), new WeakReference(input), new WeakReference(target)];
    }
}
