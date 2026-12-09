using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using UI_Framework;

namespace UI_Framework.Wpf;

internal sealed class SplitPanePanel : Grid
{
    private readonly GridSplitter splitter = new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
        ResizeBehavior = GridResizeBehavior.PreviousAndNext, KeyboardIncrement = 10, DragIncrement = 1,
        Background = SystemColors.ControlDarkBrush, Focusable = true
    };
    private SplitPaneLayout? layout;
    private bool detached;

    internal SplitPanePanel()
    {
        ClipToBounds = true;
        AutomationProperties.SetName(splitter, "Resize panes");
        Children.Add(splitter);
        splitter.DragCompleted += (_, args) => { if (!args.Canceled) PublishSize(); };
        splitter.KeyUp += (_, args) =>
        {
            if (args.Key is Key.Left or Key.Right or Key.Up or Key.Down) PublishSize();
        };
    }

    internal bool IsChrome(UIElement element) => ReferenceEquals(element, splitter);
    internal void Deactivate() { detached = true; layout = null; }

    internal void Update(SplitPaneLayout next)
    {
        var previous = layout;
        var rebuild = previous is null || previous.Axis != next.Axis;
        layout = next;
        var horizontal = next.Axis == SplitAxis.Horizontal;
        if (rebuild)
        {
            ColumnDefinitions.Clear(); RowDefinitions.Clear();
            for (var i = 0; i < 3; i++)
                if (horizontal) ColumnDefinitions.Add(new ColumnDefinition());
                else RowDefinitions.Add(new RowDefinition());
        }
        splitter.ResizeDirection = horizontal ? GridResizeDirection.Columns : GridResizeDirection.Rows;
        splitter.Cursor = horizontal ? Cursors.SizeWE : Cursors.SizeNS;
        var anyCollapsed = next.FirstCollapsed || next.SecondCollapsed;
        splitter.Visibility = anyCollapsed ? Visibility.Collapsed : Visibility.Visible;
        SetColumn(splitter, horizontal ? 1 : 0); SetRow(splitter, horizontal ? 0 : 1);
        var sizeFirst = next.SizedPane == SplitPaneTarget.First;
        var assignExtent = rebuild || previous!.FirstExtent != next.FirstExtent
            || previous.FirstCollapsed != next.FirstCollapsed
            || previous.SecondCollapsed != next.SecondCollapsed
            || previous.SizedPane != next.SizedPane
            || previous.MinimumFirst != next.MinimumFirst
            || previous.MinimumSecond != next.MinimumSecond;
        var sizedExtent = new GridLength(Math.Max(sizeFirst ? next.MinimumFirst : next.MinimumSecond, next.FirstExtent));
        var star = new GridLength(1, GridUnitType.Star);
        var zero = new GridLength(0);
        SetSlot(horizontal, 1, 0, new GridLength(anyCollapsed ? 0 : 6));
        if (next.FirstCollapsed)
        {
            SetSlot(horizontal, 0, 0, zero);
            SetSlot(horizontal, 2, next.MinimumSecond, star);
        }
        else if (next.SecondCollapsed)
        {
            SetSlot(horizontal, 0, next.MinimumFirst, star);
            SetSlot(horizontal, 2, 0, zero);
        }
        else if (sizeFirst)
        {
            SetSlot(horizontal, 0, next.MinimumFirst, assignExtent ? sizedExtent : null);
            SetSlot(horizontal, 2, next.MinimumSecond, star);
        }
        else
        {
            SetSlot(horizontal, 0, next.MinimumFirst, star);
            SetSlot(horizontal, 2, next.MinimumSecond, assignExtent ? sizedExtent : null);
        }
    }

    internal void ArrangeChild(FrameworkElement child, int index)
    {
        var horizontal = layout!.Axis == SplitAxis.Horizontal;
        SetColumn(child, horizontal ? index * 2 : 0);
        SetRow(child, horizontal ? 0 : index * 2);
        var collapsed = (index == 0 && layout.FirstCollapsed) || (index == 1 && layout.SecondCollapsed);
        child.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SetSlot(bool horizontal, int index, double min, GridLength? length)
    {
        if (horizontal)
        {
            var column = ColumnDefinitions[index];
            column.MinWidth = min;
            if (length is { } width) column.Width = width;
        }
        else
        {
            var row = RowDefinitions[index];
            row.MinHeight = min;
            if (length is { } height) row.Height = height;
        }
    }

    private void PublishSize()
    {
        if (detached || layout is not { FirstCollapsed: false, SecondCollapsed: false } current) return;
        var sizeFirst = current.SizedPane == SplitPaneTarget.First;
        var index = sizeFirst ? 0 : 2;
        var extent = current.Axis == SplitAxis.Horizontal ? ColumnDefinitions[index].ActualWidth : RowDefinitions[index].ActualHeight;
        if (!double.IsFinite(extent)) return;
        current.Resize(extent);
        if (detached) return;
        var accepted = current.ReadExtent();
        if (detached) return;
        if (!double.IsFinite(accepted) || accepted < 0) throw new InvalidOperationException("Split pane binding returned an invalid extent.");
        // A binding may normalize or reject a resize without notifying state.
        var minimum = sizeFirst ? current.MinimumFirst : current.MinimumSecond;
        var size = new GridLength(Math.Max(minimum, accepted));
        if (current.Axis == SplitAxis.Horizontal) ColumnDefinitions[index].Width = size;
        else RowDefinitions[index].Height = size;
    }
}
