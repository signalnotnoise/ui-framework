namespace UI_Framework;

public sealed record View(ViewKind Kind)
{
    private readonly ViewExtras? extras;
    internal bool HasExtras => extras is not null;

    public string? Key { get; init; }
    public string Content { get; init; } = "";
    public string? AccessibleName { get; init; }
    /// <summary>Button tooltip override: null restores automatic behavior; empty suppresses the tooltip.</summary>
    public string? TooltipText { get => extras?.TooltipText; init => extras = ((extras ?? ViewExtras.Default) with { TooltipText = value }).Normalize(); }
    /// <summary>Opaque renderer-specific description; use the platform's factory API.</summary>
    public object? PlatformContent { get; init; }
    public SplitPaneLayout? SplitLayout { get; init; }
    public IReadOnlyList<View> Children { get; init; } = [];
    public Action? Click { get; init; }
    public Action<string>? Edit { get; init; }
    public Func<string>? ReadText { get; init; }
    public bool ReadOnly { get; init; }
    public int MaximumLength { get; init; }
    public int UndoHistoryLimit { get; init; } = 100;
    public IReadOnlyList<string> Options { get; init; } = [];
    public int SelectedIndex { get; init; } = -1;
    public Action<int>? SelectionChanged { get; init; }
    public Func<int>? ReadSelectedIndex { get; init; }
    public bool Checked { get; init; }
    public Action<bool>? ToggleChanged { get; init; }
    public Func<bool>? ReadChecked { get; init; }
    public Type? ComponentType { get; init; }
    public Func<Component>? CreateComponent { get; init; }
    public Action<Component>? ConfigureComponent { get; init; }
    public bool IsMemoized { get; init; }
    public object? MemoInputs { get; init; }
    public double Gap { get; init; }
    public double Inset { get; init; }
    public double TextSize { get; init; } = TypographyTokens.Default.Body;
    public double DesiredWidth { get; init; } = double.NaN;
    public double DesiredHeight { get; init; } = double.NaN;
    public string? BackgroundColor { get; init; }
    public string? ForegroundColor { get; init; }
    public double Radius { get; init; }
    public double FlexWeight { get; init; } = 1;
    public double MinimumColumnWidth { get; init; } = 240;
    public ViewAlignment Horizontal { get; init; } = ViewAlignment.Stretch;
    public ViewAlignment Vertical { get; init; } = ViewAlignment.Stretch;
    public ButtonStyleKind ButtonAppearance { get; init; }
    public bool Enabled { get; init; } = true;
    public NavigationTransition Transition { get; init; } = NavigationTransition.FadeSlide;
    public ProgressSpec? Progress { get => extras?.Progress; init => extras = ((extras ?? ViewExtras.Default) with { Progress = value }).Normalize(); }
    public ContentAlignment TextAlignment { get; init; } = ContentAlignment.Start;
    public ViewMotion? Motion { get; init; }
    public VectorIcon? Icon { get => extras?.Icon; init => extras = ((extras ?? ViewExtras.Default) with { Icon = value }).Normalize(); }
    public BorderSpec? FrameBorder { get => extras?.FrameBorder; init => extras = ((extras ?? ViewExtras.Default) with { FrameBorder = value }).Normalize(); }
    public bool IsCompact { get => extras?.IsCompact ?? false; init => extras = ((extras ?? ViewExtras.Default) with { IsCompact = value }).Normalize(); }
    public bool Selected { get => extras?.Selected ?? false; init => extras = ((extras ?? ViewExtras.Default) with { Selected = value }).Normalize(); }
    public FocusHandle? FocusTarget { get => extras?.FocusTarget; init => extras = ((extras ?? ViewExtras.Default) with { FocusTarget = value }).Normalize(); }
    /// <summary>Single-line TextField submit callback invoked on unmodified Enter when not composing IME input.</summary>
    public Action? Submit { get => extras?.Submit; init => extras = ((extras ?? ViewExtras.Default) with { Submit = value }).Normalize(); }
    public string? PlaceholderText { get => extras?.PlaceholderText; init => extras = ((extras ?? ViewExtras.Default) with { PlaceholderText = value }).Normalize(); }
    public FontWeightKind? TextWeight { get => extras?.TextWeight; init => extras = ((extras ?? ViewExtras.Default) with { TextWeight = value }).Normalize(); }
    public string? TextFontFamily { get => extras?.TextFontFamily; init => extras = ((extras ?? ViewExtras.Default) with { TextFontFamily = value }).Normalize(); }
    public bool SingleLineText { get => extras?.SingleLineText ?? false; init => extras = ((extras ?? ViewExtras.Default) with { SingleLineText = value }).Normalize(); }
    public View Opacity(double value) => WithMotion((Motion ?? ViewMotion.Default) with { Opacity = value });
    public View Translate(double x, double y) => WithMotion((Motion ?? ViewMotion.Default) with { X = x, Y = y });
    public View Animate(AnimationProperties properties, AnimationSpec? animation) =>
        WithMotion((Motion ?? ViewMotion.Default) with { Properties = properties, Animation = animation });
    private View WithMotion(ViewMotion motion)
    {
        motion.Validate();
        return this with { Motion = motion };
    }
    /// <summary>Aligns text inside a Text or Link view; Align still places the frame itself.</summary>
    public View TextAlign(ContentAlignment alignment) => Kind is ViewKind.Text or ViewKind.Link
        ? this with { TextAlignment = alignment } : throw new InvalidOperationException("TextAlign applies only to text and link views.");
    public View Flex(double weight = 1) => this with { FlexWeight = Dimension(weight) };
    public View Align(ViewAlignment horizontal, ViewAlignment vertical = ViewAlignment.Stretch) => this with { Horizontal = horizontal, Vertical = vertical };
    public View ButtonStyle(ButtonStyleKind style) => this with { ButtonAppearance = style };
    public View IsEnabled(bool enabled) => this with { Enabled = enabled };
    public View IsReadOnly(bool readOnly) => Kind is ViewKind.TextField or ViewKind.TextEditor
        ? this with { ReadOnly = readOnly } : throw new InvalidOperationException("IsReadOnly applies only to text fields and editors.");
    /// <summary>Native user-input length limit; 0 is unlimited. Bound values are not truncated.</summary>
    public View MaxLength(int length) => Kind is ViewKind.TextField or ViewKind.TextEditor or ViewKind.PasswordField
        ? this with { MaximumLength = NonNegative(length) } : throw new InvalidOperationException("MaxLength applies only to text inputs.");
    /// <summary>Maximum undo actions; 0 disables undo. Read-only text always disables undo.</summary>
    public View UndoLimit(int limit) => Kind is ViewKind.TextField or ViewKind.TextEditor
        ? this with { UndoHistoryLimit = NonNegative(limit) } : throw new InvalidOperationException("UndoLimit applies only to text fields and editors.");
    public View Id(string key) => this with { Key = key };
    /// <summary>Sets the native automation name without changing visible content. Null restores the native name.</summary>
    public View AccessibilityLabel(string? label) => this with { AccessibleName = label };
    /// <summary>Sets Button/IconButton hint text independently of its accessible name. Null restores the default; empty suppresses it.</summary>
    public View Tooltip(string? text) => Kind == ViewKind.Button
        ? this with { TooltipText = text } : throw new InvalidOperationException("Tooltip applies only to buttons.");
    /// <summary>Skip parent-driven component rebuilds when these immutable input values compare equal.</summary>
    public View Memo(object? inputs) => Kind == ViewKind.Component
        ? this with { IsMemoized = true, MemoInputs = inputs }
        : throw new InvalidOperationException("Memo applies only to component descriptions.");
    public View Spacing(double value) => this with { Gap = Dimension(value) };
    public View Padding(double value) => this with { Inset = value };
    public View FontSize(double value) => this with { TextSize = value };
    public View FontWeight(FontWeightKind? weight) => weight is null or FontWeightKind.Regular or FontWeightKind.Medium or FontWeightKind.SemiBold or FontWeightKind.Bold
        ? this with { TextWeight = weight }
        : throw new ArgumentOutOfRangeException(nameof(weight));
    public View FontFamily(string? family)
    {
        if (family is null) return this with { TextFontFamily = null };
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        return this with { TextFontFamily = family };
    }
    public View Monospace(bool monospace = true) => this with { TextFontFamily = monospace ? TypographyTokens.MonospaceFontFamily : null };
    /// <summary>Renders Text or Link on a single line with character-ellipsis truncation instead of wrapping.</summary>
    public View SingleLine(bool singleLine = true) => Kind is ViewKind.Text or ViewKind.Link
        ? this with { SingleLineText = singleLine }
        : throw new InvalidOperationException("SingleLine applies only to text and link views.");
    /// <summary>Displays hint text inside an empty TextField, TextEditor, or PasswordField without changing the bound string.</summary>
    public View Placeholder(string? text) => Kind is ViewKind.TextField or ViewKind.TextEditor or ViewKind.PasswordField
        ? this with { PlaceholderText = string.IsNullOrEmpty(text) ? null : text }
        : throw new InvalidOperationException("Placeholder applies only to text inputs.");
    public View Width(double value) => this with { DesiredWidth = Dimension(value) };
    public View Height(double value) => this with { DesiredHeight = Dimension(value) };
    public View Background(string color) => this with { BackgroundColor = color };
    public View Foreground(string color) => this with { ForegroundColor = color };
    public View CornerRadius(double value) => this with { Radius = Dimension(value) };
    /// <summary>Applies or clears a uniform frame border. Null color or zero thickness clears the border.</summary>
    public View Border(string? color, double thickness = 1)
    {
        var width = Dimension(thickness);
        if (color is null || width == 0) return this with { FrameBorder = null };
        ArgumentException.ThrowIfNullOrWhiteSpace(color);
        return this with { FrameBorder = new(color, width) };
    }
    /// <summary>Uses compact zero-padding native button sizing that fills its frame and ignores the automatic 36-DIP height floor.</summary>
    public View Compact(bool compact = true) => Kind == ViewKind.Button
        ? this with { IsCompact = compact } : throw new InvalidOperationException("Compact applies only to buttons.");
    /// <summary>Marks a button or tab button as active/selected in scoped styles.</summary>
    public View IsSelected(bool selected = true) => Kind == ViewKind.Button
        ? this with { Selected = selected } : throw new InvalidOperationException("IsSelected applies only to buttons.");
    /// <summary>Attaches a UI-thread focus handle to request native keyboard focus on this control.</summary>
    public View Focus(FocusHandle? handle) => this with { FocusTarget = handle };
    /// <summary>Attaches or clears a submit callback invoked on unmodified Enter in a single-line TextField.</summary>
    public View OnSubmit(Action? submit) => Kind == ViewKind.TextField
        ? this with { Submit = submit }
        : throw new InvalidOperationException("OnSubmit applies only to single-line text fields.");
    /// <summary>Collapses or restores the second pane of a SplitPane while keeping both panes mounted.</summary>
    public View CollapseSecond(bool collapsed = true) => Kind == ViewKind.SplitPane && SplitLayout is { } split
        ? this with { SplitLayout = split with { SecondCollapsed = collapsed } }
        : throw new InvalidOperationException("CollapseSecond applies only to split panes.");
    /// <summary>Chooses whether the first or second pane owns the bound extent in a SplitPane.</summary>
    public View SplitSizedPane(SplitPaneTarget target)
    {
        if (Kind != ViewKind.SplitPane || SplitLayout is not { } split)
            throw new InvalidOperationException("SplitSizedPane applies only to split panes.");
        if (target is not (SplitPaneTarget.First or SplitPaneTarget.Second))
            throw new ArgumentOutOfRangeException(nameof(target));
        return this with { SplitLayout = split with { SizedPane = target } };
    }
    private static double Dimension(double value) => double.IsFinite(value) && value >= 0
        ? value : throw new ArgumentOutOfRangeException(nameof(value), "Use a finite, non-negative dimension.");
    private static int NonNegative(int value) => value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
}
