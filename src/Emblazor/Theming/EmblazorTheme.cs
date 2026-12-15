namespace Emblazor;

/// <summary>
/// A complete set of CSS classes for every component slot. Built-in themes are in <see cref="EmblazorThemes"/>.
/// To customize one, copy it with <c>with</c>:
/// <code>EmblazorThemes.Bootstrap with { Button = EmblazorThemes.Bootstrap.Button with { Root = "btn rounded-pill" } }</code>
/// Each component's slots are declared next to the component, as part of this partial record.
/// </summary>
public sealed partial record EmblazorTheme
{
    public required string Name { get; init; }

    /// <summary>
    /// An optional stylesheet that maps Emblazor's <c>data-</c> state attributes onto the framework's own
    /// look (for example Bootstrap's invalid-field styling). Loaded automatically with the components.
    /// </summary>
    public string? Stylesheet { get; init; }
}
