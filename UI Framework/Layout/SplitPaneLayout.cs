namespace UI_Framework;

/// <summary>Bound pane extent in pixels; horizontal means side by side, vertical means stacked.</summary>
public sealed record SplitPaneLayout(double FirstExtent, Action<double> Resize, Func<double> ReadExtent,
    SplitAxis Axis = SplitAxis.Horizontal, double MinimumFirst = 100, double MinimumSecond = 100,
    bool FirstCollapsed = false)
{
    public bool SecondCollapsed { get; init; }
    public SplitPaneTarget SizedPane { get; init; } = SplitPaneTarget.First;
}
