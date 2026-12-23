namespace Emblazor;

/// <summary>
/// A button shown on every row of the enclosing <see cref="EGrid{TItem}"/>. Clicking it runs the grid's
/// <c>OnRowAction</c> with this <see cref="Name"/> and the row's key; without JavaScript it's a plain form post.
/// </summary>
public sealed class ERowAction<TItem> : ComponentBase, IDisposable
{
    [CascadingParameter] private EGrid<TItem>? Grid { get; set; }

    /// <summary>Identifies the action in <c>RowAction.Name</c>.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>The button text. Defaults to <see cref="Name"/>.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>Asks for confirmation before running, e.g. <c>Delete this person?</c></summary>
    [Parameter] public string? Confirm { get; set; }

    /// <summary>Styles the action as destructive.</summary>
    [Parameter] public bool Danger { get; set; }

    /// <summary>
    /// Makes the action a link instead of a server action. <c>{0}</c> is replaced with the row's key,
    /// e.g. <c>/people/{0}/edit</c>.
    /// </summary>
    [Parameter] public string? Href { get; set; }

    /// <summary>Which rows show the action. The server refuses it for a row that didn't.</summary>
    [Parameter] public Func<TItem, bool>? IsVisible { get; set; }

    /// <summary>
    /// Which rows show the action disabled. The server refuses it for a row that did, judged when the row was
    /// rendered, so check again in <c>OnRowAction</c> if the answer can change while a page is open.
    /// </summary>
    [Parameter] public Func<TItem, bool>? IsDisabled { get; set; }

    internal string DisplayLabel => Label ?? Name;

    internal bool IsConditional => IsVisible is not null || IsDisabled is not null;

    protected override void OnInitialized()
    {
        if (Grid is null)
        {
            throw new InvalidOperationException("ERowAction must be placed inside an EGrid.");
        }

        if (!RowActionName.IsValid(Name))
        {
            throw new ArgumentException($"'{Name}' isn't a valid row action Name. Use letters, digits, '-' and '_'.", nameof(Name));
        }

        Grid.AddRowAction(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Grid?.RemoveRowAction(this);
}

internal static class RowActionName
{
    public static bool IsValid(string name) =>
        name.Length is > 0 and <= 64 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
