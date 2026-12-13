namespace KindlingUI;

/// <summary>
/// A complete set of CSS classes for every component slot. Built-in themes are in <see cref="KindlingThemes"/>.
/// To customize one, copy it with <c>with</c>:
/// <code>KindlingThemes.Bootstrap with { Button = KindlingThemes.Bootstrap.Button with { Root = "btn rounded-pill" } }</code>
/// Each component's slots are declared next to the component, as part of this partial record.
/// </summary>
public sealed partial record KindlingTheme
{
    public required string Name { get; init; }

    /// <summary>
    /// An optional stylesheet that maps KindlingUI's <c>data-</c> state attributes onto the framework's own
    /// look (for example Bootstrap's invalid-field styling). Loaded automatically with the components.
    /// </summary>
    public string? Stylesheet { get; init; }
}
