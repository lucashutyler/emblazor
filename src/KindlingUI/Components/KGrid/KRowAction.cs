namespace KindlingUI;

/// <summary>
/// A button shown on every row of the enclosing <see cref="KGrid{TItem}"/>. Clicking it runs the grid's
/// <c>OnRowAction</c> with this <see cref="Name"/> and the row's key; without JavaScript it's a plain form post.
/// </summary>
public sealed class KRowAction : ComponentBase, IDisposable
{
    [CascadingParameter] private IRowActionHost? Host { get; set; }

    /// <summary>Identifies the action in <c>RowAction.Name</c>.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>The button text. Defaults to <see cref="Name"/>.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>Asks for confirmation before running, e.g. <c>Delete this person?</c></summary>
    [Parameter] public string? Confirm { get; set; }

    /// <summary>Styles the action as destructive.</summary>
    [Parameter] public bool Danger { get; set; }

    /// <summary>
    /// Makes the action a link instead of a server action. <c>{0}</c> is replaced with the row's key,
    /// e.g. <c>/people/{0}/edit</c>.
    /// </summary>
    [Parameter] public string? Href { get; set; }

    internal string Label => Text ?? Name;

    protected override void OnInitialized()
    {
        if (Host is null)
        {
            throw new InvalidOperationException("KRowAction must be placed inside a KGrid.");
        }

        if (!RowActionName.IsValid(Name))
        {
            throw new ArgumentException($"'{Name}' isn't a valid row action Name. Use letters, digits, '-' and '_'.", nameof(Name));
        }

        Host.AddRowAction(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Host?.RemoveRowAction(this);
}

internal interface IRowActionHost
{
    void AddRowAction(KRowAction action);

    void RemoveRowAction(KRowAction action);
}

internal static class RowActionName
{
    public static bool IsValid(string name) =>
        name.Length is > 0 and <= 64 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
