namespace UI_Framework;

/// <summary>One titled page in a Tabs view. Page identity follows the content view's key,
/// or its position when unkeyed, like other container children.</summary>
public sealed record TabPage(string Title, View Content);
