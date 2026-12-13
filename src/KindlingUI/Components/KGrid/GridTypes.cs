namespace KindlingUI;

public enum SortDirection
{
    Ascending,
    Descending,
}

public enum GridSelectionMode
{
    None,
    Single,
    Multiple,
}

public enum ColumnAlign
{
    Start,
    Center,
    End,
}

/// <summary>Loads one page of grid data from any source, for data that isn't an <see cref="IQueryable{T}"/>.</summary>
public delegate ValueTask<KGridItemsResult<TItem>> KGridItemsProvider<TItem>(KGridItemsRequest<TItem> request);

/// <summary>What the grid needs: which rows, in what order, matching which filters. All values come from the URL.</summary>
public sealed record KGridItemsRequest<TItem>
{
    public int StartIndex { get; init; }

    /// <summary>The page size, or null to return every row.</summary>
    public int? Count { get; init; }

    /// <summary>The sorted column's name (its field path, e.g. <c>Address.City</c>), or null.</summary>
    public string? SortBy { get; init; }

    public SortDirection SortDirection { get; init; }

    /// <summary>Column filters from the query string, keyed by column name. Values are what the user typed.</summary>
    public IReadOnlyDictionary<string, string> Filters { get; init; } = new Dictionary<string, string>();

    public CancellationToken CancellationToken { get; init; }
}

public sealed record KGridItemsResult<TItem>(IReadOnlyList<TItem> Items, int TotalItemCount);

/// <summary>The rows selected in a grid. <see cref="Keys"/> are converted to the grid's key type.</summary>
public sealed record GridSelection<TItem>(IReadOnlyList<object> Keys);

/// <summary>What the grid needs to render a column's inline editor.</summary>
internal interface IGridEditor
{
    /// <summary><c>input</c>, <c>textarea</c>, <c>select</c> or <c>checkbox</c>.</summary>
    string Kind { get; }

    string InputType { get; }

    string? Step { get; }

    IReadOnlyDictionary<string, object> Constraints { get; }

    /// <summary>Choices for a select editor, each with the sort value a cell showing it gets.</summary>
    IEnumerable<(string Value, string Text, string? Sort)> Options { get; }

    /// <summary><c>Intl.NumberFormat</c> options as JSON, for showing an edited number formatted. Null when the format has none.</summary>
    string? NumberFormat { get; }

    bool AllowsEmpty { get; }
}
