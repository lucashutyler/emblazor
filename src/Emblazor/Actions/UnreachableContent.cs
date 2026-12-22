namespace Emblazor.Actions;

/// <summary>
/// Cascaded over content that action requests don't render, such as a grid's rows. A server action in it could never
/// be found again when posted, so declaring one there fails at render time instead.
/// </summary>
internal sealed record UnreachableContent(string Where, string Instead)
{
    public static readonly UnreachableContent Grid = new("an EGrid's columns, toolbar or empty and error content", "Use an ERowAction for a per-row action, or put it outside the grid.");

    public static readonly UnreachableContent Tree = new("an ETreeView's item template", "Put it outside the tree, or link to a page that has it.");

    public InvalidOperationException Refuse(string component) => new(
        $"{component} can't run a server action inside {Where}: an action request doesn't render that content, so the server couldn't find the {component} when it posted. {Instead}");
}
