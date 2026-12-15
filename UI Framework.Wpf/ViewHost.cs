using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Documents;
using System.Windows.Media;
using UI_Framework;
namespace UI_Framework.Wpf;

public sealed class ViewHost : ContentControl, IDisposable
{
    static ViewHost()
    {
        FocusableProperty.OverrideMetadata(typeof(ViewHost), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(ViewHost), new FrameworkPropertyMetadata(false));
    }

    private static readonly bool ignoreMemo = AppContext.TryGetSwitch("UI_Framework.IgnoreMemo", out var enabled) && enabled;
    private static readonly Dictionary<string, FontFamily> fontFamilies = new(StringComparer.Ordinal);
    private readonly ViewSession session;
    private Node? root;
    private NodeSnapshot? initialSnapshot;
    private bool queued, disposed;
    private bool refreshing, faulted;

    public ViewHost(Func<View> body) : this(body, null) { }

    internal ViewHost(Func<View> body, NodeSnapshot? snapshot)
    {
        initialSnapshot = snapshot;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        session = new(body);
        session.Invalidated += Schedule;
        try { Refresh(); }
        catch (Exception error)
        {
            try { Dispose(); }
            catch (Exception cleanupError)
            {
                throw new AggregateException("Initial render failed and host cleanup also failed.", error, cleanupError);
            }
            throw;
        }
    }

    private void Schedule()
    {
        Dispatcher.VerifyAccess();
        if (queued || disposed || faulted) return;
        queued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(() =>
        {
            if (queued && !disposed) Refresh();
        }));
    }

    internal void ScheduleRefresh() => Schedule();

    public void Refresh()
    {
        Dispatcher.VerifyAccess();
        ObjectDisposedException.ThrowIf(disposed, this);
        if (refreshing) throw new InvalidOperationException("A host cannot refresh during its own render or cleanup callback.");
        queued = false;
        refreshing = true;
        try
        {
            var view = session.BuildCandidate(out var commit);
            Validate(view);
            try
            {
                var nextRoot = Patch(root, view, initialSnapshot);
                initialSnapshot = null;
                root = nextRoot;
                Content = nextRoot.Element;
                commit();
                faulted = false;
            }
            catch (Exception error)
            {
                // Native callbacks cannot be rolled back. Never reuse a partially patched tree.
                faulted = true;
                queued = false;
                initialSnapshot = null;
                var failedRoot = root;
                root = null;
                Content = null;
                try { failedRoot?.Dispose(); }
                catch (Exception cleanupError)
                {
                    throw new AggregateException("Rendering failed and tree cleanup also failed.", error, cleanupError);
                }
                throw;
            }
        }
        finally { refreshing = false; }
    }

    private static void Validate(View view)
    {
        HashSet<FocusHandle>? focusHandles = null;
        Validate(view, ref focusHandles);
    }

    private static void Validate(View view, ref HashSet<FocusHandle>? focusHandles)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.Motion?.Validate();
        // Explicit patterns compile to value checks without repeated enum metadata lookups.
        // Regression coverage checks every declared value when these enums grow.
        if (view.Kind is not (ViewKind.Text or ViewKind.Button or ViewKind.TextField or ViewKind.VStack
                or ViewKind.HStack or ViewKind.Component or ViewKind.Toggle or ViewKind.Scroll
                or ViewKind.VirtualList or ViewKind.FlexRow or ViewKind.AdaptiveGrid or ViewKind.Navigation
                or ViewKind.TextEditor or ViewKind.PasswordField or ViewKind.Picker or ViewKind.Platform or ViewKind.FlexColumn or ViewKind.SplitPane or ViewKind.Icon
                or ViewKind.Progress or ViewKind.Link or ViewKind.Tabs or ViewKind.Overlay or ViewKind.Box)
            || view.Horizontal is not (ViewAlignment.Stretch or ViewAlignment.Start or ViewAlignment.Center or ViewAlignment.End)
            || view.Vertical is not (ViewAlignment.Stretch or ViewAlignment.Start or ViewAlignment.Center or ViewAlignment.End)
            || view.TextAlignment is not (ContentAlignment.Start or ContentAlignment.Center or ContentAlignment.End)
            || view.ButtonAppearance is not (ButtonStyleKind.Secondary or ButtonStyleKind.Primary or ButtonStyleKind.Quiet or ButtonStyleKind.Tab)
            || view.Transition is not (NavigationTransition.None or NavigationTransition.FadeSlide))
            throw new InvalidOperationException("View contains an unknown kind, alignment, appearance or transition.");
        if (view.Children is null || view.Options is null || view.Content is null)
            throw new InvalidOperationException("View content and collections cannot be null.");
        if (view.HasExtras)
        {
            if (view.TooltipText is not null && view.Kind != ViewKind.Button)
                throw new InvalidOperationException("Tooltip applies only to buttons.");
            if (view.IsCompact && view.Kind != ViewKind.Button)
                throw new InvalidOperationException("Compact applies only to buttons.");
            if (view.Selected && view.Kind != ViewKind.Button)
                throw new InvalidOperationException("IsSelected applies only to buttons.");
            if (view.Submit is not null && view.Kind != ViewKind.TextField)
                throw new InvalidOperationException("OnSubmit applies only to single-line text fields.");
            if (view.PlaceholderText is not null && view.Kind is not (ViewKind.TextField or ViewKind.TextEditor or ViewKind.PasswordField))
                throw new InvalidOperationException("Placeholder applies only to text inputs.");
            if (view.SingleLineText && view.Kind is not (ViewKind.Text or ViewKind.Link))
                throw new InvalidOperationException("SingleLine applies only to text and link views.");
            if (view.TextWeight is { } weight && weight is not (FontWeightKind.Regular or FontWeightKind.Medium or FontWeightKind.SemiBold or FontWeightKind.Bold))
                throw new InvalidOperationException("View contains an unknown font weight.");
            if (view.TextFontFamily is not null && string.IsNullOrWhiteSpace(view.TextFontFamily))
                throw new InvalidOperationException("FontFamily cannot be empty or whitespace.");
            if (view.FrameBorder is { } border)
            {
                if (!border.IsValid)
                    throw new InvalidOperationException("Border requires a color and a finite, non-negative thickness.");
                _ = ColorConverter.ConvertFromString(border.Color);
            }
            if (view.Icon is not null)
            {
                if (view.Kind is not (ViewKind.Icon or ViewKind.Button))
                    throw new InvalidOperationException("Icons require an Icon or Button view.");
                if (view.Kind == ViewKind.Button && string.IsNullOrWhiteSpace(view.Content) && string.IsNullOrWhiteSpace(view.AccessibleName))
                    throw new InvalidOperationException("An icon-only button requires an accessible name.");
                _ = IconGeometry.Get(view.Icon);
            }
            else if (view.Kind == ViewKind.Icon) throw new InvalidOperationException("An Icon view requires a vector definition.");
        }
        else if (view.Kind == ViewKind.Icon)
        {
            throw new InvalidOperationException("An Icon view requires a vector definition.");
        }
        static bool Dimension(double value) => double.IsFinite(value) && value >= 0;
        if (!Dimension(view.Gap) || !Dimension(view.Inset) || !Dimension(view.Radius) || !Dimension(view.FlexWeight)
            || !(double.IsNaN(view.DesiredWidth) || Dimension(view.DesiredWidth))
            || !(double.IsNaN(view.DesiredHeight) || Dimension(view.DesiredHeight))
            || !double.IsFinite(view.TextSize) || view.TextSize <= 0
            || !double.IsFinite(view.MinimumColumnWidth) || view.MinimumColumnWidth <= 0
            || view.MaximumLength < 0 || view.UndoHistoryLimit < 0)
            throw new InvalidOperationException("View dimensions and editor limits are invalid.");
        if (view.Kind != ViewKind.Component && (view.ComponentType is not null || view.CreateComponent is not null
            || view.ConfigureComponent is not null || view.IsMemoized))
            throw new InvalidOperationException("Component metadata requires a Component view.");
        if (view.Kind != ViewKind.Platform && view.PlatformContent is not null)
            throw new InvalidOperationException("Platform content requires a Platform view.");
        if (view.Kind is not (ViewKind.VStack or ViewKind.HStack or ViewKind.FlexRow or ViewKind.FlexColumn or ViewKind.SplitPane or ViewKind.AdaptiveGrid
            or ViewKind.Scroll or ViewKind.Navigation or ViewKind.VirtualList or ViewKind.Tabs or ViewKind.Overlay) && view.Children.Count != 0)
            throw new InvalidOperationException("This view kind does not accept declarative children.");
        if (view.Kind == ViewKind.Progress && view.Progress is not { IsValid: true })
            throw new InvalidOperationException("Progress requires a finite positive maximum and a value within [0, maximum].");
        if (view.Kind != ViewKind.Progress && view.Progress is not null)
            throw new InvalidOperationException("Progress state requires a Progress view.");
        if (view.Kind == ViewKind.Tabs && (view.Children.Count == 0 || view.Children.Count != view.Options.Count
            || view.Options.Any(title => title is null)))
            throw new InvalidOperationException("Tabs requires one non-null title per page and at least one page.");
        if (view.Kind == ViewKind.Platform && (view.PlatformContent is not NativeViewDescriptor || view.Children.Count != 0))
            throw new InvalidOperationException("Use WpfUI.Native<T>() without declarative children for a native WPF island.");
        if (view.Kind == ViewKind.Navigation && (view.Children.Count == 0 || view.Children.Any(child => string.IsNullOrEmpty(child.Key))))
            throw new InvalidOperationException("Navigation requires at least one uniquely keyed screen.");
        if (view.Kind == ViewKind.VirtualList && !double.IsNaN(view.DesiredHeight)
            && (!double.IsFinite(view.DesiredHeight) || view.DesiredHeight <= 0))
            throw new InvalidOperationException("VirtualList requires a finite, positive viewport height or a finite parent viewport.");
        if (view.Kind == ViewKind.Scroll && view.Children.Count != 1)
            throw new InvalidOperationException("A Scroll view requires exactly one child.");
        if (view.Kind == ViewKind.SplitPane)
        {
            if (view.Children.Count != 2 || view.SplitLayout is not { } split
                || split.Axis is not (SplitAxis.Horizontal or SplitAxis.Vertical)
                || split.SizedPane is not (SplitPaneTarget.First or SplitPaneTarget.Second)
                || (split.FirstCollapsed && split.SecondCollapsed)
                || !Dimension(split.FirstExtent) || !Dimension(split.MinimumFirst) || !Dimension(split.MinimumSecond)
                || split.Resize is null || split.ReadExtent is null)
                throw new InvalidOperationException("SplitPane requires two children, valid extents, one uncollapsed pane and a size binding.");
        }
        else if (view.SplitLayout is not null) throw new InvalidOperationException("Split layout metadata requires a SplitPane view.");
        if (view.Kind == ViewKind.Component && (view.ComponentType is null || view.CreateComponent is null))
            throw new InvalidOperationException("Use UI.Component<T>() to describe a component.");
        if (view.FocusTarget is { } focusHandle)
        {
            focusHandles ??= new(ReferenceEqualityComparer.Instance);
            if (!focusHandles.Add(focusHandle))
                throw new InvalidOperationException("A FocusHandle cannot be attached to multiple views in the same tree.");
        }
        HashSet<string>? keys = null;
        foreach (var child in view.Children)
        {
            if (child is null) throw new InvalidOperationException("View children cannot be null.");
            if (view.Kind == ViewKind.VirtualList && string.IsNullOrEmpty(child.Key))
                throw new InvalidOperationException("Every VirtualList row requires a stable, nonempty key.");
            if (child.Key is { } key)
            {
                keys ??= [];
                if (!keys.Add(key)) throw new InvalidOperationException($"Duplicate sibling key: {key}");
            }
            Validate(child, ref focusHandles);
        }
    }

    private static Node Patch(Node? node, View view, NodeSnapshot? snapshot = null)
    {
        var previousNode = node;
        var created = node is null || node.View.Kind != view.Kind || node.View.Key != view.Key
            || node.View.ComponentType != view.ComponentType
            || view.Kind == ViewKind.Platform && node.Control is NativeControlHost retainedNative && !retainedNative.Matches(view.PlatformContent);
        if (created)
        {
            node = null;
        }
        try
        {
            if (created) node = new Node(view, snapshot?.Matches(view) == true ? snapshot : null);
            ArgumentNullException.ThrowIfNull(node);
            var previous = node.View;
            node.View = view; // Event handlers always read the latest description.
            if (view.Motion is not null || previous.Motion is not null)
                NodeAnimation.Patch(node.Frame, created ? null : previous.Motion, view.Motion, created);
            if (created || previous.AccessibleName != view.AccessibleName
                || view.Kind == ViewKind.Button && (view.Icon is not null || previous.Icon is not null))
            {
                var target = node.Control is NativeControlHost nativeHost ? nativeHost.Element : node.Control;
                var name = view.AccessibleName ?? (view.Kind == ViewKind.Button && view.Icon is not null ? view.Content : null);
                if (name is null)
                {
                    if (!created || node.Control is not NativeControlHost) target.ClearValue(System.Windows.Automation.AutomationProperties.NameProperty);
                }
                else if (System.Windows.Automation.AutomationProperties.GetName(target) != name)
                    System.Windows.Automation.AutomationProperties.SetName(target, name);
            }
            // Avoid boxing and dependency-property work when retained layout is unchanged.
            var padding = new Thickness(view.Inset);
            if (node.Frame.Padding != padding) node.Frame.Padding = padding;
            if (!node.Frame.Width.Equals(view.DesiredWidth)) node.Frame.Width = view.DesiredWidth;
            if (!node.Frame.Height.Equals(view.DesiredHeight)) node.Frame.Height = view.DesiredHeight;
            var radius = new CornerRadius(view.Radius);
            if (node.Frame.CornerRadius != radius) node.Frame.CornerRadius = radius;
            if (created || previous.Horizontal != view.Horizontal)
                node.Frame.HorizontalAlignment = view.Horizontal switch { ViewAlignment.Start => HorizontalAlignment.Left, ViewAlignment.Center => HorizontalAlignment.Center, ViewAlignment.End => HorizontalAlignment.Right, _ => HorizontalAlignment.Stretch };
            if (created || previous.Vertical != view.Vertical)
                node.Frame.VerticalAlignment = view.Vertical switch { ViewAlignment.Start => VerticalAlignment.Top, ViewAlignment.Center => VerticalAlignment.Center, ViewAlignment.End => VerticalAlignment.Bottom, _ => VerticalAlignment.Stretch };
            if (created || previous.Enabled != view.Enabled) node.Frame.IsEnabled = view.Enabled;
            if (node.Control is Button styledButton)
            {
                if (created || previous.ButtonAppearance != view.ButtonAppearance)
                    ThemeStyles.SetAppearance(styledButton, view.ButtonAppearance);
                if (view.HasExtras || previous.HasExtras)
                {
                    if ((view.IsCompact || previous.IsCompact) && (created || previous.IsCompact != view.IsCompact))
                    {
                        ThemeStyles.SetCompact(styledButton, view.IsCompact);
                        if (view.IsCompact)
                        {
                            styledButton.Padding = new Thickness(0);
                            styledButton.HorizontalAlignment = HorizontalAlignment.Stretch;
                            styledButton.VerticalAlignment = VerticalAlignment.Stretch;
                        }
                        else
                        {
                            styledButton.Padding = new Thickness(12, 6, 12, 6);
                            styledButton.HorizontalAlignment = HorizontalAlignment.Left;
                            styledButton.ClearValue(FrameworkElement.VerticalAlignmentProperty);
                        }
                    }
                    if ((view.Selected || previous.Selected) && (created || previous.Selected != view.Selected))
                        ThemeStyles.SetIsSelected(styledButton, view.Selected);
                }
            }
            if ((view.HasExtras || previous.HasExtras)
                && (view.FrameBorder is not null || previous.FrameBorder is not null)
                && (created || !Equals(previous.FrameBorder, view.FrameBorder)))
            {
                if (view.FrameBorder is { Thickness: > 0 } border)
                {
                    node.Frame.BorderBrush = Brush(border.Color);
                    var thickness = new Thickness(border.Thickness);
                    if (node.Frame.BorderThickness != thickness) node.Frame.BorderThickness = thickness;
                }
                else
                {
                    if (node.Frame.BorderBrush is not null) node.Frame.BorderBrush = null;
                    if (node.Frame.BorderThickness != default) node.Frame.BorderThickness = default;
                }
            }
            if (created || previous.BackgroundColor != view.BackgroundColor)
                node.Frame.Background = Brush(view.BackgroundColor);
            if (created || previous.ForegroundColor != view.ForegroundColor)
            {
                if (view.ForegroundColor is null) node.Frame.ClearValue(TextElement.ForegroundProperty);
                else TextElement.SetForeground(node.Frame, Brush(view.ForegroundColor));
                if (node.Control is Control native)
                {
                    if (view.ForegroundColor is null) native.ClearValue(Control.ForegroundProperty);
                    else native.Foreground = Brush(view.ForegroundColor);
                }
                else if (node.Control is LinkElement linkElement)
                {
                    if (view.ForegroundColor is null) linkElement.Link.ClearValue(TextElement.ForegroundProperty);
                    else linkElement.Link.Foreground = Brush(view.ForegroundColor);
                }
            }
            if (view.HasExtras || previous.HasExtras)
            {
                if ((view.TextWeight is not null || previous.TextWeight is not null)
                    && (created || previous.TextWeight != view.TextWeight))
                {
                    if (view.TextWeight is null)
                    {
                        node.Frame.ClearValue(TextElement.FontWeightProperty);
                        if (node.Control is Control weightControl) weightControl.ClearValue(Control.FontWeightProperty);
                    }
                    else
                    {
                        var fontWeight = ResolveFontWeight(view.TextWeight.Value);
                        TextElement.SetFontWeight(node.Frame, fontWeight);
                        if (node.Control is Control weightControl) weightControl.FontWeight = fontWeight;
                    }
                }
                if ((view.TextFontFamily is not null || previous.TextFontFamily is not null)
                    && (created || previous.TextFontFamily != view.TextFontFamily))
                {
                    if (view.TextFontFamily is null)
                    {
                        node.Frame.ClearValue(TextElement.FontFamilyProperty);
                        if (node.Control is Control familyControl) familyControl.ClearValue(Control.FontFamilyProperty);
                    }
                    else
                    {
                        var fontFamily = ResolveFontFamily(view.TextFontFamily);
                        TextElement.SetFontFamily(node.Frame, fontFamily);
                        if (node.Control is Control familyControl) familyControl.FontFamily = fontFamily;
                    }
                }
            }
            switch (node.Control)
            {
                case IconElement icon:
                    icon.Update(view.Icon!, view.TextSize);
                    break;
                case LinkElement link:
                    link.Update(view.Content, view.TextSize, view.TextAlignment, view.SingleLineText);
                    break;
                case ProgressBar progress:
                    var progressSpec = view.Progress!;
                    if (!progress.Maximum.Equals(progressSpec.Maximum)) progress.Maximum = progressSpec.Maximum;
                    if (progress.IsIndeterminate != progressSpec.IsIndeterminate) progress.IsIndeterminate = progressSpec.IsIndeterminate;
                    if (!progress.Value.Equals(progressSpec.Value)) progress.Value = progressSpec.Value;
                    break;
                case TabControl tabs:
                    PatchTabs(node, view, tabs);
                    break;
                case NavigationSurface navigation:
                    navigation.Update(view.Children, view.Transition);
                    break;
                case VirtualListControl list:
                    list.Update(view.Children, view.Gap);
                    break;
                case ViewHost componentHost:
                    if (!created && (ignoreMemo || componentHost.queued || !view.IsMemoized || !previous.IsMemoized
                        || !Equals(view.MemoInputs, previous.MemoInputs)))
                    {
                        componentHost.Refresh();
                    }
                    break;
                case TextBlock text:
                    if (text.Text != view.Content) text.Text = view.Content;
                    if (!text.FontSize.Equals(view.TextSize)) text.FontSize = view.TextSize;
                    var textAlignment = view.TextAlignment switch
                    {
                        ContentAlignment.Center => System.Windows.TextAlignment.Center,
                        ContentAlignment.End => System.Windows.TextAlignment.Right,
                        _ => System.Windows.TextAlignment.Left
                    };
                    if (text.TextAlignment != textAlignment) text.TextAlignment = textAlignment;
                    var textWrapping = view.SingleLineText ? TextWrapping.NoWrap : TextWrapping.Wrap;
                    if (text.TextWrapping != textWrapping) text.TextWrapping = textWrapping;
                    var textTrimming = view.SingleLineText ? TextTrimming.CharacterEllipsis : TextTrimming.None;
                    if (text.TextTrimming != textTrimming) text.TextTrimming = textTrimming;
                    break;
                case Button button:
                    // Content is object-valued: equal labels can be distinct string instances.
                    // Avoid invalidating the presenter when the displayed value is unchanged.
                    if (view.Icon is not null || previous.Icon is not null) IconButtonContent.Patch(button, view);
                    else if (!Equals(button.Content, view.Content)) button.Content = view.Content;
                    if (view.TooltipText is not null || previous.TooltipText is not null || view.Icon is not null || previous.Icon is not null)
                        ButtonTooltip.Patch(button, view);
                    if (!button.FontSize.Equals(view.TextSize)) button.FontSize = view.TextSize;
                    break;
                case CheckBox toggle:
                    if (!Equals(toggle.Content, view.Content)) toggle.Content = view.Content;
                    if (!toggle.FontSize.Equals(view.TextSize)) toggle.FontSize = view.TextSize;
                    if (toggle.IsChecked != view.Checked)
                    {
                        node.Updating = true;
                        try { toggle.IsChecked = view.Checked; }
                        finally { node.Updating = false; }
                    }
                    break;
                case TextBox input:
                    if (!input.FontSize.Equals(view.TextSize)) input.FontSize = view.TextSize;
                    if (created || input.IsReadOnly != view.ReadOnly) input.IsReadOnly = view.ReadOnly;
                    if (created || input.MaxLength != view.MaximumLength) input.MaxLength = view.MaximumLength;
                    var undoLimit = view.ReadOnly ? 0 : view.UndoHistoryLimit;
                    // Reassigning UndoLimit clears history, so only change it when necessary.
                    if (input.UndoLimit != undoLimit) input.UndoLimit = undoLimit;
                    if (created || input.IsUndoEnabled != (undoLimit > 0)) input.IsUndoEnabled = undoLimit > 0;
                    if (input.Text != view.Content)
                    {
                        var caret = input.SelectionStart;
                        node.Updating = true;
                        try
                        {
                            input.Text = view.Content;
                            var desiredCaret = Math.Min(caret, input.Text.Length);
                            if (input.SelectionStart != desiredCaret) input.SelectionStart = desiredCaret;
                        }
                        finally { node.Updating = false; }
                    }
                    if (view.Kind == ViewKind.TextField && (view.HasExtras || previous.HasExtras)
                        && (view.Submit is not null || previous.Submit is not null))
                        TextFieldSubmit.Patch(node, view.Submit);
                    if ((view.HasExtras || previous.HasExtras)
                        && (view.PlaceholderText is not null || previous.PlaceholderText is not null))
                        InputPlaceholder.Patch(node, view);
                    break;
                case PasswordBox password:
                    if (!password.FontSize.Equals(view.TextSize)) password.FontSize = view.TextSize;
                    if (created || password.MaxLength != view.MaximumLength) password.MaxLength = view.MaximumLength;
                    node.Updating = true;
                    try { if (password.Password != view.Content) password.Password = view.Content; }
                    finally { node.Updating = false; }
                    if ((view.HasExtras || previous.HasExtras)
                        && (view.PlaceholderText is not null || previous.PlaceholderText is not null))
                        InputPlaceholder.Patch(node, view);
                    break;
                case ComboBox picker:
                    if (!picker.FontSize.Equals(view.TextSize)) picker.FontSize = view.TextSize;
                    node.Updating = true;
                    try
                    {
                        if (created || !previous.Options.SequenceEqual(view.Options)) picker.ItemsSource = view.Options;
                        var selectedIndex = view.SelectedIndex >= 0 && view.SelectedIndex < view.Options.Count ? view.SelectedIndex : -1;
                        if (created || picker.SelectedIndex != selectedIndex) picker.SelectedIndex = selectedIndex;
                    }
                    finally { node.Updating = false; }
                    break;
                case ScrollViewer scroll:
                    var scrollChild = Patch(node.Children.FirstOrDefault(), view.Children[0], node.RestoredChild(view.Children[0], 0));
                    node.Children = [scrollChild];
                    scroll.Content = scrollChild.Element;
                    break;
                case Panel panel:
                    if (panel is SplitPanePanel splitPanel) splitPanel.Update(view.SplitLayout!);
                    else if (panel is FlexColumnPanel column) column.Update(view.Children, view.Gap);
                    else if (panel is Grid grid && view.Kind == ViewKind.FlexRow)
                    {
                        grid.ColumnDefinitions.Clear();
                        foreach (var child in view.Children)
                        {
                            if (grid.ColumnDefinitions.Count > 0) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(view.Gap) });
                            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = !double.IsNaN(child.DesiredWidth) || child.FlexWeight == 0
                                ? GridLength.Auto : new GridLength(child.FlexWeight, GridUnitType.Star) });
                        }
                    }
                    if (panel is AdaptivePanel adaptive)
                    {
                        adaptive.MinimumColumnWidth = view.MinimumColumnWidth;
                        adaptive.Gap = view.Gap;
                        adaptive.InvalidateMeasure();
                    }
                    var old = node.Children;
                    // Most state updates keep the same siblings in the same order.
                    // Patch those directly instead of allocating reconciliation collections.
                    var sameOrder = old.Count == view.Children.Count && panel.Children.Count == old.Count + (panel is SplitPanePanel ? 1 : 0);
                    for (var i = 0; sameOrder && i < old.Count; i++)
                    {
                        var child = view.Children[i];
                        sameOrder = old[i].View.Kind == child.Kind && old[i].View.Key == child.Key
                            && old[i].View.ComponentType == child.ComponentType
                            && (child.Kind != ViewKind.Platform || old[i].Control is NativeControlHost nativeChild && nativeChild.Matches(child.PlatformContent))
                            && ReferenceEquals(panel.Children[i], old[i].Element);
                    }
                    if (sameOrder)
                    {
                        for (var i = 0; i < old.Count; i++)
                        {
                            Patch(old[i], view.Children[i], node.RestoredChild(view.Children[i], i));
                            SetChildLayout(panel, old[i].Element, i, old.Count, view.Gap, view.Kind);
                        }
                        break;
                    }
                    var keyed = old.Where(n => n.View.Key != null).ToDictionary(n => n.View.Key!);
                    var next = new List<Node>();
                    try
                    {
                        for (var i = 0; i < view.Children.Count; i++)
                        {
                            var child = view.Children[i];
                            Node? match = child.Key is { } key ? keyed.GetValueOrDefault(key)
                                : i < old.Count && old[i].View.Key is null ? old[i] : null;
                            next.Add(Patch(match, child, node.RestoredChild(child, i)));
                        }
                        var removedNodes = old.Except(next).ToArray();
                        foreach (var removed in removedNodes) removed.Detach();
                        foreach (var removed in removedNodes) removed.Dispose();
                        var retained = next.Select(n => n.Element).ToHashSet();
                        for (var i = panel.Children.Count - 1; i >= 0; i--)
                            if (!retained.Contains(panel.Children[i]) && !(panel is SplitPanePanel chrome && chrome.IsChrome(panel.Children[i]))) panel.Children.RemoveAt(i);
                        Dictionary<UIElement, int>? targetPositions = null;
                        for (var i = 0; i < next.Count; i++)
                        {
                            var element = next[i].Element;
                            if (i >= panel.Children.Count || !ReferenceEquals(panel.Children[i], element))
                            {
                                // A forward move (e.g. first row to last) leaves the next
                                // desired child adjacent. Move the displaced row once instead
                                // of detaching every intervening themed subtree.
                                if (i + 1 < panel.Children.Count && ReferenceEquals(panel.Children[i + 1], element))
                                {
                                    if (targetPositions is null)
                                    {
                                        targetPositions = new(next.Count);
                                        for (var position = 0; position < next.Count; position++)
                                            targetPositions.Add(next[position].Element, position);
                                    }
                                    var displaced = panel.Children[i];
                                    if (targetPositions.TryGetValue(displaced, out var destination) && destination > i)
                                    {
                                        panel.Children.RemoveAt(i);
                                        panel.Children.Insert(Math.Min(destination, panel.Children.Count), displaced);
                                    }
                                }
                                if (i >= panel.Children.Count || !ReferenceEquals(panel.Children[i], element))
                                {
                                    panel.Children.Remove(element);
                                    panel.Children.Insert(i, element);
                                }
                            }
                            SetChildLayout(panel, element, i, next.Count, view.Gap, view.Kind);
                        }
                        node.Children = next;
                    }
                    catch (Exception error)
                    {
                        List<Exception>? errors = null;
                        foreach (var added in next.Except(old)) added.Detach();
                        foreach (var added in next.Except(old))
                        {
                            try { added.Dispose(); }
                            catch (Exception cleanupError) { (errors ??= [error]).Add(cleanupError); }
                        }
                        if (errors is not null) throw new AggregateException("Child patch and cleanup failed.", errors);
                        throw;
                    }
                    break;
                case NativeControlHost nativeHost:
                    nativeHost.Update((NativeViewDescriptor)view.PlatformContent!);
                    break;
            }
            if ((view.HasExtras || previous.HasExtras) && (view.FocusTarget is not null || previous.FocusTarget is not null))
                NodeFocus.Patch(node, created ? null : previous.FocusTarget, view.FocusTarget);
            node.Restored = null;
            if (created) previousNode?.Dispose();
            return node;
        }
        catch (Exception error)
        {
            if (created && node is not null)
            {
                try { node.Dispose(); }
                catch (Exception cleanupError)
                {
                    throw new AggregateException("Rendering failed and replacement-node cleanup also failed.", error, cleanupError);
                }
            }
            throw;
        }
    }

    private static void PatchTabs(Node node, View view, TabControl tabs)
    {
        var old = node.Children;
        var keyed = old.Where(child => child.View.Key != null).ToDictionary(child => child.View.Key!);
        var next = new List<Node>(view.Children.Count);
        Node[] removed = [];
        try
        {
            for (var i = 0; i < view.Children.Count; i++)
            {
                var child = view.Children[i];
                Node? match = child.Key is { } key ? keyed.GetValueOrDefault(key)
                    : i < old.Count && old[i].View.Key is null ? old[i] : null;
                next.Add(Patch(match, child, node.RestoredChild(child, i)));
            }
            // Commit the child list before running removed-page cleanup callbacks so a
            // throwing Dispose cannot strand newly mounted pages outside the tree the
            // host's fault cleanup traverses; the catch below also releases them.
            removed = old.Except(next).ToArray();
            node.Children = next;
            foreach (var child in removed) child.Detach();
            foreach (var child in removed) child.Dispose();
        // A page element has one logical parent, so detach contents before reassigning
        // items whenever the page structure changed; titles alone patch in place.
        var structureMatches = tabs.Items.Count == next.Count;
        for (var i = 0; structureMatches && i < next.Count; i++)
            structureMatches = tabs.Items[i] is TabItem existing && ReferenceEquals(existing.Content, next[i].Element);
        node.Updating = true;
        try
        {
            if (!structureMatches)
            {
                foreach (TabItem item in tabs.Items) item.Content = null;
                while (tabs.Items.Count > next.Count) tabs.Items.RemoveAt(tabs.Items.Count - 1);
                while (tabs.Items.Count < next.Count) tabs.Items.Add(new TabItem());
                for (var i = 0; i < next.Count; i++) ((TabItem)tabs.Items[i]).Content = next[i].Element;
            }
            for (var i = 0; i < next.Count; i++)
            {
                var item = (TabItem)tabs.Items[i];
                if (!Equals(item.Header, view.Options[i])) item.Header = view.Options[i];
            }
            var selectedIndex = view.SelectedIndex >= 0 && view.SelectedIndex < next.Count ? view.SelectedIndex : -1;
            if (tabs.SelectedIndex != selectedIndex) tabs.SelectedIndex = selectedIndex;
        }
        finally { node.Updating = false; }
        }
        catch (Exception error)
        {
            // Node disposal is guarded, so pages also reached by host fault cleanup
            // release exactly once; retained old pages stay with that cleanup. Removed
            // pages after a throwing one are outside node.Children, so release them here.
            List<Exception>? errors = null;
            foreach (var added in next.Except(old).Concat(removed)) added.Detach();
            foreach (var added in next.Except(old).Concat(removed))
            {
                try { added.Dispose(); }
                catch (Exception cleanupError) { (errors ??= [error]).Add(cleanupError); }
            }
            if (errors is not null) throw new AggregateException("Tab page patch and cleanup failed.", errors);
            throw;
        }
    }

    private static void SetChildLayout(Panel panel, FrameworkElement element, int index, int count, double gap, ViewKind kind)
    {
        if (panel is SplitPanePanel split) split.ArrangeChild(element, index);
        else if (panel is FlexColumnPanel) { if (Grid.GetRow(element) != index * 2) Grid.SetRow(element, index * 2); }
        else if (panel is Grid && kind == ViewKind.FlexRow && Grid.GetColumn(element) != index * 2) Grid.SetColumn(element, index * 2);
        var margin = panel is AdaptivePanel or Grid ? new Thickness(0) : panel is StackPanel { Orientation: Orientation.Vertical }
            ? new Thickness(0, 0, 0, index < count - 1 ? gap : 0)
            : new Thickness(0, 0, index < count - 1 ? gap : 0, 0);
        if (element.Margin != margin) element.Margin = margin;
    }

    private static FontWeight ResolveFontWeight(FontWeightKind weight) => weight switch
    {
        FontWeightKind.Medium => FontWeights.Medium,
        FontWeightKind.SemiBold => FontWeights.SemiBold,
        FontWeightKind.Bold => FontWeights.Bold,
        _ => FontWeights.Regular
    };

    private static FontFamily ResolveFontFamily(string family)
    {
        if (!fontFamilies.TryGetValue(family, out var resolved))
        {
            resolved = new FontFamily(family);
            fontFamilies.Add(family, resolved);
        }
        return resolved;
    }

    private static Brush? Brush(string? color)
    {
        if (color is null) return null;
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    public void Dispose()
    {
        Dispatcher.VerifyAccess();
        if (refreshing) throw new InvalidOperationException("A host cannot be disposed during its own render callback.");
        Deactivate();
        var previousRoot = root;
        root = null;
        Content = null;
        previousRoot?.Dispose();
    }

    // Detach the entire subtree before running any user cleanup hook. A hook may pump
    // dispatcher messages; no sibling scheduled for removal should render during it.
    internal void Deactivate()
    {
        if (disposed) return;
        disposed = true;
        queued = false;
        session.Dispose();
        root?.Detach();
    }

    internal NodeSnapshot? Capture() => root?.Capture();


}

