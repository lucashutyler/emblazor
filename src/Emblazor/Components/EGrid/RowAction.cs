namespace Emblazor;

/// <summary>
/// A row action (an <see cref="ERowAction{TItem}"/> button) clicked for one row. By default the client leaves the row
/// as it is; call <see cref="RemoveRow"/> after a delete, or <see cref="RefreshRow"/> after changing the item.
/// </summary>
public sealed record RowAction<TItem>
{
    internal RowAction(string name, object key)
    {
        Name = name;
        Key = key;
    }

    /// <summary>The <see cref="ERowAction{TItem}.Name"/> of the clicked action.</summary>
    public string Name { get; }

    /// <summary>The row's key, converted to the type of the grid's <c>ItemKey</c> expression.</summary>
    public object Key { get; }

    internal bool Remove { get; private set; }

    internal TItem? RefreshedItem { get; private set; }

    internal bool Refresh { get; private set; }

    internal string? Error { get; private set; }

    /// <summary>Removes the row from the grid without reloading the page.</summary>
    public void RemoveRow() => Remove = true;

    /// <summary>Re-renders the row on the server from <paramref name="item"/> and swaps it in.</summary>
    public void RefreshRow(TItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        RefreshedItem = item;
        Refresh = true;
    }

    /// <summary>Reports that the action failed; the message is shown as an error toast.</summary>
    public void Fail(string message) => Error = message;
}
