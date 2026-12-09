namespace UI_Framework;

/// <summary>Semantic status foreground and subtle surface tokens. Apply at a renderer's theme boundary.</summary>
public sealed record StatusTokens
{
    public static StatusTokens Default { get; } = new();
    public string Success { get; init; } = "#157347";
    public string SuccessSurface { get; init; } = "#E8F5EE";
    public string Warning { get; init; } = "#9A5B00";
    public string WarningSurface { get; init; } = "#FFF4E5";
    public string Danger { get; init; } = "#B42318";
    public string DangerSurface { get; init; } = "#FDECEC";
    public string Info { get; init; } = "#1D5FA7";
    public string InfoSurface { get; init; } = "#EAF3FC";
}
