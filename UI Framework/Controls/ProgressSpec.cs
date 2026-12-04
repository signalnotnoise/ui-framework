namespace UI_Framework;

/// <summary>Progress display state: a determinate value in [0, Maximum], or an indeterminate
/// activity display where the value is not shown. Maximum must be finite and positive;
/// Value must be finite and within [0, Maximum].</summary>
public sealed record ProgressSpec(double Value, double Maximum = 1, bool IsIndeterminate = false)
{
    internal bool IsValid => double.IsFinite(Maximum) && Maximum > 0
        && double.IsFinite(Value) && Value >= 0 && Value <= Maximum;
}
