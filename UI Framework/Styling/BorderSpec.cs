namespace UI_Framework;

/// <summary>Immutable frame border color and uniform thickness in DIPs.</summary>
public sealed record BorderSpec(string Color, double Thickness = 1)
{
    internal bool IsValid => !string.IsNullOrWhiteSpace(Color) && double.IsFinite(Thickness) && Thickness >= 0;
}
