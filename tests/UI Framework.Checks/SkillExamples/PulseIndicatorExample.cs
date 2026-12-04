using UI_Framework;
using static UI_Framework.UI;

/// <summary>Framework-only status indicator: a steady center with a halo that fades
/// out and back on a 1.7-second cycle while active. Inactive is static, and removing
/// the indicator removes its animation with the view.</summary>
public sealed class PulseIndicatorExample : Component
{
    private static readonly AnimationSpec pulse =
        AnimationSpec.Pulse(TimeSpan.FromSeconds(1.7), AnimationEasing.Linear);
    private readonly State<bool> active = new(false);
    private readonly State<bool> present = new(true);

    public void SetActive(bool value) => active.Value = value;
    public void SetPresent(bool value) => present.Value = value;

    public override View Body() => present.Value ? Indicator() : Text("Indicator removed");

    private View Indicator() => Overlay(
        Text("").Id("halo").Width(44).Height(44).CornerRadius(22)
            .Background("#2E7D32")
            .Align(ViewAlignment.Center, ViewAlignment.Center)
            .Opacity(active.Value ? .85 : 0)
            .Animate(AnimationProperties.Opacity, active.Value ? pulse : null),
        Text("").Id("center").Width(18).Height(18).CornerRadius(9)
            .Background(active.Value ? "#2E7D32" : "#9E9E9E")
            .Align(ViewAlignment.Center, ViewAlignment.Center)
            .AccessibilityLabel(active.Value ? "Active" : "Inactive"));
}
