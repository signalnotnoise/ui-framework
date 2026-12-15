namespace UI_Framework;

/// <summary>Sparse optional metadata stored out-of-line so ordinary View records stay compact.</summary>
internal sealed record ViewExtras
{
    internal static readonly ViewExtras Default = new();
    public string? TooltipText { get; init; }
    public ProgressSpec? Progress { get; init; }
    public VectorIcon? Icon { get; init; }
    public BorderSpec? FrameBorder { get; init; }
    public bool IsCompact { get; init; }
    public bool Selected { get; init; }
    public FocusHandle? FocusTarget { get; init; }
    public Action? Submit { get; init; }
    public string? PlaceholderText { get; init; }
    public FontWeightKind? TextWeight { get; init; }
    public string? TextFontFamily { get; init; }
    public bool SingleLineText { get; init; }

    internal ViewExtras? Normalize() =>
        TooltipText is null && Progress is null && Icon is null && FrameBorder is null
        && !IsCompact && !Selected && FocusTarget is null && Submit is null
        && PlaceholderText is null && TextWeight is null
        && TextFontFamily is null && !SingleLineText
            ? null
            : this;
}
