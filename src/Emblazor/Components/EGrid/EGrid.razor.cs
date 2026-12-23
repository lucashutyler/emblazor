using System.Text;
using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using Emblazor.Actions;
using Emblazor.Binding;
using Emblazor.Rendering;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace Emblazor;

/// <summary>
/// A data grid that renders a plain table first, then sorts, filters and edits in the browser. Loaded rows
/// sort and filter on the client; with <see cref="PageSize"/> or <see cref="ItemsProvider"/>, sorting,
/// filtering and paging run on the server through the query string. Edits and row actions post to the page.
/// </summary>
public partial class EGrid<TItem> : EmblazorComponentBase
{
    private readonly List<EColumnBase<TItem>> _columns = [];
    private readonly List<ERowAction<TItem>> _rowActions = [];
    private RowActionTickets? _tickets;
    private MemberPath<TItem, object>? _key;
    private LambdaExpression? _keyExpression;
    private GridQuery _query = new("", null, false, 1, new Dictionary<string, string>());
    private IReadOnlyList<TItem> _rows = [];
    private bool[] _filteredOut = [];
    private int _totalItems;
    private int _page = 1;
    private Exception? _loadError;
    private TItem? _regionItem;
    private bool _hasRegionItem;

    /// <summary>The rows. Without <see cref="PageSize"/>, every row is loaded and sorting and filtering happen in the browser.</summary>
    [Parameter] public IQueryable<TItem>? Items { get; set; }

    /// <summary>Loads rows from any source. Sorting, filtering and paging are passed to it from the URL.</summary>
    [Parameter] public EGridItemsProvider<TItem>? ItemsProvider { get; set; }

    /// <summary>Identifies a row, e.g. <c>p => p.Id</c>. Required for editing, row actions and selection.</summary>
    [Parameter] public Expression<Func<TItem, object>>? ItemKey { get; set; }

    /// <summary>
    /// Rows per page. Setting it moves sorting, filtering and paging to the server. When no sort is chosen, pages
    /// follow the order of <see cref="Items"/>, or <see cref="ItemKey"/> when a database query has none.
    /// </summary>
    [Parameter] public int? PageSize { get; set; }

    /// <summary>Identifies the grid on the page and prefixes its URL state. Required when a page has more than one grid.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>The grid's <see cref="EColumn{TItem, TValue}"/>, <see cref="ETemplateColumn{TItem}"/> and <see cref="ERowAction{TItem}"/> children.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Runs when someone edits a cell. Load the item by key, call <see cref="RowUpdate{TItem}.ApplyTo"/>, and save.</summary>
    [Parameter] public EventCallback<RowUpdate<TItem>> OnRowUpdated { get; set; }

    /// <summary>Runs when someone clicks an <see cref="ERowAction{TItem}"/>.</summary>
    [Parameter] public EventCallback<RowAction<TItem>> OnRowAction { get; set; }

    /// <summary>Whether rows can be selected, one at a time or several.</summary>
    [Parameter] public ESelectionMode SelectionMode { get; set; }

    /// <summary>Runs with every selected key whenever the selection changes.</summary>
    [Parameter] public EventCallback<GridSelection> OnSelectionChanged { get; set; }

    /// <summary>Which rows start selected.</summary>
    [Parameter] public Func<TItem, bool>? IsRowSelected { get; set; }

    /// <summary>Adds a button that downloads the visible rows as CSV.</summary>
    [Parameter] public bool Exportable { get; set; }

    /// <summary>Lets people drag column edges to resize. Widths are remembered in the browser.</summary>
    [Parameter] public bool ResizableColumns { get; set; }

    /// <summary>Lets people drag headers to reorder columns. The order is remembered in the browser.</summary>
    [Parameter] public bool ReorderableColumns { get; set; }

    /// <summary>Adds a menu for showing and hiding columns. Choices are remembered in the browser.</summary>
    [Parameter] public bool ColumnPicker { get; set; }

    /// <summary>Shown when there are no rows.</summary>
    [Parameter] public RenderFragment? EmptyContent { get; set; }

    /// <summary>Shown when loading the rows fails.</summary>
    [Parameter] public RenderFragment? ErrorContent { get; set; }

    /// <summary>Shown while <see cref="Items"/> is null, as during streaming rendering. Defaults to the Loading string.</summary>
    [Parameter] public RenderFragment? LoadingContent { get; set; }

    /// <summary>Content shown above the table, next to the grid's own buttons.</summary>
    [Parameter] public RenderFragment? Toolbar { get; set; }

    /// <summary>A caption that names the table for assistive technology.</summary>
    [Parameter] public string? Caption { get; set; }

    /// <summary>
    /// Names the table and, on a paged grid, its page links. Defaults to the <see cref="Caption"/>. Set one or the
    /// other on every grid of a page that has several.
    /// </summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Extra classes for a row.</summary>
    [Parameter] public Func<TItem, string?>? RowClass { get; set; }

    /// <summary>Classes added to the theme's for this instance.</summary>
    [Parameter] public GridClasses? Classes { get; set; }

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private IServiceProvider Services { get; set; } = default!;

    [Inject] private ILogger<EGrid<TItem>> Logger { get; set; } = default!;

    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    /// <summary>The most rows a grid hands over at once, to export or to select across pages.</summary>
    internal const int MaxAllRows = 10_000;

    private const string AllRowsHeader = "Emblazor-All-Rows";

    private bool _tooManyRows;

    private string FormName => FormNameFor("egrid", Name);

    // A region query for every row rather than a page of them, which only export and multiple selection need.
    private bool WantsAllRows => !IsClientMode && (Exportable || SelectionMode == ESelectionMode.Multiple)
        && PageRequest.RegionQueries.Contains(FormName) && HttpContext?.Request.Headers[AllRowsHeader].ToString() == FormName;

    private string ActionFormId => ActionForm.IdFor(FormName);

    private string FilterFormId => FormName + "-filters";

    private string PickerId => FormName + "-columns";

    private string? PagerName => (AriaLabel ?? Caption) is { } name ? string.Format(Strings.PaginationOf, name) : null;

    private EColumnBase<TItem>? NamingColumn => _columns.FirstOrDefault(c => c.Visible);

    // Keys may hold characters an id may not.
    private string SelectId(string key) => $"{FormName}-select-{Convert.ToHexString(Encoding.UTF8.GetBytes(key))}";

    private string QueryPrefix => GridQuery.PrefixFor(Name);

    private bool IsLoading => Items is null && ItemsProvider is null;

    private bool IsClientMode => ItemsProvider is null && PageSize is null;

    private bool HasSelection => SelectionMode != ESelectionMode.None;

    private bool HasEditing => _columns.Any(c => c.IsEditable);

    private bool HasRowActions => _rowActions.Count > 0;

    private bool HasFilters => _columns.Any(c => c.CanFilter);

    private bool IsInteractiveGrid => HasEditing || HasSelection;

    private int ColumnCount => _columns.Count + (HasSelection ? 1 : 0) + (HasRowActions ? 1 : 0);

    internal void AddColumn(EColumnBase<TItem> column) => _columns.Add(column);

    internal void RemoveColumn(EColumnBase<TItem> column) => _columns.Remove(column);

    internal void AddRowAction(ERowAction<TItem> action) => _rowActions.Add(action);

    internal void RemoveRowAction(ERowAction<TItem> action) => _rowActions.Remove(action);

    private RowActionTickets Tickets => _tickets ??=
        new(Services.GetRequiredService<IDataProtectionProvider>(), FormName, HttpContext?.User.Identity?.Name);

    public override Task SetParametersAsync(ParameterView parameters)
    {
        // A null Items is how a grid looks while its data loads, so only leaving both out is a mistake.
        if (!parameters.TryGetValue<IQueryable<TItem>>(nameof(Items), out _) && !parameters.TryGetValue<EGridItemsProvider<TItem>>(nameof(ItemsProvider), out _))
        {
            throw new InvalidOperationException("EGrid needs Items or ItemsProvider to get its rows from.");
        }

        return base.SetParametersAsync(parameters);
    }

    protected override void OnParametersSet()
    {
        if (Items is not null && ItemsProvider is not null)
        {
            throw new InvalidOperationException("Set either Items or ItemsProvider on EGrid, not both.");
        }

        if (PageSize is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(PageSize), PageSize, "PageSize must be positive.");
        }

        if (ItemKey is not null && _key is null)
        {
            _key = MemberPath<TItem, object>.Parse(ItemKey);
            _keyExpression = GridExpressions.Unboxed(ItemKey);
        }
    }

    private Task LoadAsync()
    {
        EnsureKeyWhereNeeded();
        if (IsActionRequest)
        {
            return Task.CompletedTask;
        }

        MarkupOrder.Sort(this, _columns);
        MarkupOrder.Sort(this, _rowActions);
        EnsureColumnNamesAreUnique();
        EnsurePagingCanBeStable();
        _query = GridQuery.Parse(Navigation.Uri, QueryPrefix);
        return LoadRowsAsync();
    }

    private void EnsureKeyWhereNeeded()
    {
        if (_key is null && (HasEditing || HasRowActions || HasSelection))
        {
            throw new InvalidOperationException("EGrid needs an ItemKey (e.g. ItemKey=\"p => p.Id\") for editing, row actions and selection.");
        }
    }

    private void EnsureColumnNamesAreUnique()
    {
        var duplicate = _columns.GroupBy(c => c.ColumnName, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"EGrid '{FormName}' has more than one column named '{duplicate.Key}', so URLs, edits and saved layouts couldn't tell them apart. " +
                "Show a property in one EColumn, and use an ETemplateColumn with its own Name for another view of it.");
        }
    }

    private void EnsurePagingCanBeStable()
    {
        if (PageSize is not null && _key is null && Items is not null && !GridExpressions.HasStableOrder(Items))
        {
            throw new InvalidOperationException(
                $"EGrid '{FormName}' pages a query that has no order, so a database may repeat or skip rows between pages. " +
                "Set ItemKey, or order Items with OrderBy.");
        }
    }

    private async Task LoadRowsAsync()
    {
        var cancellation = HttpContext?.RequestAborted ?? CancellationToken.None;
        var (sortColumn, descending) = ResolveSort();
        var filters = ResolveFilters();
        try
        {
            if (WantsAllRows)
            {
                await LoadAllRowsAsync(sortColumn, descending, filters, cancellation);
            }
            else if (ItemsProvider is not null)
            {
                var page = _query.Page;
                var result = await ProvideAsync(ItemsProvider, page, sortColumn, descending, filters, cancellation);
                if (PageSize is { } size && page > PageCount(result.TotalItemCount, size))
                {
                    page = PageCount(result.TotalItemCount, size);
                    result = await ProvideAsync(ItemsProvider, page, sortColumn, descending, filters, cancellation);
                }

                _rows = result.Items;
                _totalItems = result.TotalItemCount;
                _page = page;
            }
            else if (Items is not null && PageSize is { } pageSize)
            {
                var query = Filtered(Items, filters);
                _totalItems = await CountAsync(query, cancellation);
                _page = Math.Min(_query.Page, PageCount(_totalItems, pageSize));
                query = Sorted(query, sortColumn, descending).Skip((_page - 1) * pageSize).Take(pageSize);
                _rows = await MaterializeAsync(query, cancellation);
            }
            else if (Items is not null)
            {
                _rows = await MaterializeAsync(SortedByColumn(Items, sortColumn, descending), cancellation);
                _totalItems = _rows.Count;
                var matchers = filters.Select(f => f.Column.Matcher(f.Term)).ToArray();
                _filteredOut = _rows.Select(row => !matchers.All(matches => matches(row))).ToArray();
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "EGrid '{Grid}' couldn't load its rows.", FormName);
            _loadError = ex;
            _rows = [];
        }
    }

    private async Task LoadAllRowsAsync(
        EColumnBase<TItem>? sortColumn, bool descending, List<(EColumnBase<TItem> Column, string Term)> filters, CancellationToken cancellation)
    {
        _page = 1;
        if (ItemsProvider is not null)
        {
            var result = await ProvideAsync(ItemsProvider, 1, sortColumn, descending, filters, cancellation, count: MaxAllRows + 1);
            _totalItems = result.TotalItemCount;
            _tooManyRows = _totalItems > MaxAllRows;
            if (!_tooManyRows && result.Items.Count < _totalItems)
            {
                throw new InvalidOperationException($"ItemsProvider returned {result.Items.Count} of {_totalItems} rows when asked for all of them.");
            }

            _rows = _tooManyRows ? [] : result.Items;
            return;
        }

        var query = Filtered(Items!, filters);
        _totalItems = await CountAsync(query, cancellation);
        _tooManyRows = _totalItems > MaxAllRows;
        _rows = _tooManyRows ? [] : await MaterializeAsync(Sorted(query, sortColumn, descending), cancellation);
    }

    private static int PageCount(int totalItems, int pageSize) => Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));

    private ValueTask<EGridItemsResult<TItem>> ProvideAsync(
        EGridItemsProvider<TItem> provider, int page, EColumnBase<TItem>? sortColumn, bool descending,
        List<(EColumnBase<TItem> Column, string Term)> filters, CancellationToken cancellation, int? count = null) =>
        provider(new EGridItemsRequest<TItem>
        {
            StartIndex = PageSize is { } size ? (int)Math.Min((long)(page - 1) * size, int.MaxValue) : 0,
            Count = count ?? PageSize,
            SortBy = sortColumn?.ColumnName,
            SortDirection = descending ? ESortDirection.Descending : ESortDirection.Ascending,
            Filters = filters.ToDictionary(f => f.Column.ColumnName, f => f.Term),
            CancellationToken = cancellation,
            Sorting = source => Sorted(source, sortColumn, descending),
            Filtering = source => Filtered(source, filters),
        });

    private static IQueryable<TItem> Filtered(IQueryable<TItem> query, List<(EColumnBase<TItem> Column, string Term)> filters) =>
        filters.Aggregate(query, (filtered, filter) => filter.Column.ApplyFilter(filtered, filter.Term));

    private IQueryable<TItem> SortedByColumn(IQueryable<TItem> query, EColumnBase<TItem>? column, bool descending)
    {
        if (column is null)
        {
            return query;
        }

        query = column.ApplySort(query, descending, thenBy: false);
        return _keyExpression is null ? query : GridExpressions.Sort(query, _keyExpression, descending: false, thenBy: true);
    }

    // Pages are cut out of an ordered query, or a database is free to return a row on two of them.
    private IQueryable<TItem> Sorted(IQueryable<TItem> query, EColumnBase<TItem>? column, bool descending) =>
        column is null && _keyExpression is not null && !GridExpressions.HasStableOrder(query)
            ? GridExpressions.Sort(query, _keyExpression, descending: false, thenBy: false)
            : SortedByColumn(query, column, descending);

    private (EColumnBase<TItem>? Column, bool Descending) ResolveSort()
    {
        if (_query.SortBy is { } sortBy)
        {
            var requested = _columns.FirstOrDefault(c => c.CanSort && string.Equals(c.ColumnName, sortBy, StringComparison.OrdinalIgnoreCase));
            return (requested, _query.Descending);
        }

        var initial = _columns.FirstOrDefault(c => c.CanSort && c.InitialSort is not null);
        return (initial, initial?.InitialSort == ESortDirection.Descending);
    }

    private List<(EColumnBase<TItem> Column, string Term)> ResolveFilters() =>
        _columns
            .Where(c => c.CanFilter && _query.Filters.ContainsKey(c.ColumnName))
            .Select(c => (c, _query.Filters[c.ColumnName]))
            .ToList();

    private static async Task<int> CountAsync(IQueryable<TItem> query, CancellationToken cancellation)
    {
        // EF Core's CountAsync would need a reference to EF Core. Every async provider can stream a grouped count.
        if (query is not IAsyncEnumerable<TItem> || query.GroupBy(_ => 1).Select(group => group.Count()) is not IAsyncEnumerable<int> counts)
        {
            return query.Count();
        }

        await foreach (var count in counts.WithCancellation(cancellation))
        {
            return count;
        }

        return 0;
    }

    private static async Task<IReadOnlyList<TItem>> MaterializeAsync(IQueryable<TItem> query, CancellationToken cancellation)
    {
        if (query is not IAsyncEnumerable<TItem> asyncRows)
        {
            return query.ToList();
        }

        var rows = new List<TItem>();
        await foreach (var row in asyncRows.WithCancellation(cancellation))
        {
            rows.Add(row);
        }

        return rows;
    }

    private string KeyText(TItem item) => ValueConverter.ToInputValue(_key!.Getter(item)) ?? "";

    private bool TryParseKey(string? text, out object key)
    {
        key = default!;
        if (_key is null || string.IsNullOrEmpty(text) || !ValueConverter.TryConvert(text, _key.Property.PropertyType, out var converted) || converted is null)
        {
            return false;
        }

        key = converted;
        return true;
    }

    private Task HandleActionAsync(EmblazorAction action)
    {
        EnsureKeyWhereNeeded();
        if (action.Type is null && action.Single("e.row") is not null)
        {
            return HandleRowActionAsync(action);
        }

        return action.Type switch
        {
            "update" => HandleUpdateAsync(action),
            "row" => HandleRowActionAsync(action),
            "select" => HandleSelectAsync(action),
            _ => Reject(Strings.UnknownAction),
        };
    }

    private async Task HandleUpdateAsync(EmblazorAction action)
    {
        if (!OnRowUpdated.HasDelegate)
        {
            await Reject(Strings.EditsNotAccepted);
            return;
        }

        if (!TryParseKey(action.Key, out var key))
        {
            await Reject(Strings.InvalidRowKey);
            return;
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        var originals = new Dictionary<string, object?>(StringComparer.Ordinal);
        string? uncheckedColumn = null;
        var editedColumns = new Dictionary<string, EColumnBase<TItem>>(StringComparer.Ordinal);
        foreach (var column in _columns.Where(c => c.IsEditable))
        {
            if (!action.TryGetValue(column.ColumnName, out var raw))
            {
                continue;
            }

            if (!column.TryConvert(raw, out var value))
            {
                errors[column.ColumnName] = [Strings.InvalidValue];
                continue;
            }

            var messages = column.Validate(value, needsInstance: () => uncheckedColumn = column.ColumnName);
            if (messages.Count > 0)
            {
                errors[column.ColumnName] = [.. messages];
                continue;
            }

            values[column.ColumnName] = value;
            editedColumns[column.ColumnName] = column;
            if (action.Single("o." + column.ColumnName) is { } posted && column.TryConvert(posted, out var original))
            {
                originals[column.ColumnName] = original;
            }
        }

        if (errors.Count > 0)
        {
            PageRequest.SetResult(ActionResponse.Invalid(errors));
            return;
        }

        if (values.Count == 0)
        {
            await Reject(Strings.NoEditableValues);
            return;
        }

        var update = new RowUpdate<TItem>(key, values, originals, editedColumns, uncheckedColumn, Services);
        await OnRowUpdated.InvokeAsync(update);
        if (update.HasErrors)
        {
            PageRequest.SetResult(ActionResponse.Invalid(update.Errors.ToDictionary(e => e.Key, e => e.Value.ToArray())));
            return;
        }

        var cells = values.ToDictionary(
            v => v.Key,
            v => new GridCellResult(editedColumns[v.Key].FormatDisplay(v.Value), ValueConverter.ToInputValue(v.Value), EColumnBase<TItem>.SortValueOf(v.Value)));
        // Templates and the predicates of row actions may show the new values differently.
        var rowDependsOnItem = _columns.Any(c => c.HasTemplate) || _rowActions.Any(a => a.IsConditional);
        SetRegionItem(update.WasApplied && rowDependsOnItem, update.AppliedItem);
        PageRequest.SetResult(new ActionResponse { Data = new { cells }, WantsRegion = _hasRegionItem });
    }

    private async Task HandleRowActionAsync(EmblazorAction action)
    {
        string? name;
        string? keyText;
        string? ticket;
        if (action.Type == "row")
        {
            name = action.Single("e.name");
            keyText = action.Key;
            ticket = action.Single("e.ticket");
        }
        else
        {
            var composite = action.Single("e.row") ?? "";
            var separator = composite.IndexOf(':');
            name = separator > 0 ? composite[..separator] : null;
            keyText = separator > 0 ? composite[(separator + 1)..] : null;
            ticket = keyText;
        }

        var offered = _rowActions.Where(a => a.Name == name && a.Href is null).ToArray();
        if (!OnRowAction.HasDelegate || name is null || offered.Length == 0)
        {
            await Reject(Strings.UnknownAction);
            return;
        }

        if (offered.Any(a => a.IsConditional))
        {
            var ticketKey = Tickets.Redeem(name, ticket);
            if (ticketKey is null || (action.Type == "row" && keyText != ticketKey))
            {
                await Reject(Strings.RowActionUnavailable);
                return;
            }

            keyText = ticketKey;
        }

        if (!TryParseKey(keyText, out var key))
        {
            await Reject(Strings.InvalidRowKey);
            return;
        }

        var declared = offered[0];
        var step = declared.Confirm is null ? null : new ConfirmationStep(ActionFormId, null, declared.Confirm, declared.Danger, [("e.row", action.Single("e.row") ?? "")]);
        if (HoldForConfirmation(action, step))
        {
            return;
        }

        var rowAction = new RowAction<TItem>(name, key);
        await OnRowAction.InvokeAsync(rowAction);
        if (rowAction.Error is { } error)
        {
            if (IsActionRequest)
            {
                PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status422UnprocessableEntity, error));
            }
            else
            {
                Toasts.Error(error);
            }

            return;
        }

        SetRegionItem(rowAction.Refresh, rowAction.RefreshedItem);
        PageRequest.SetResult(new ActionResponse { Data = new { remove = rowAction.Remove }, WantsRegion = _hasRegionItem });
    }

    private async Task HandleSelectAsync(EmblazorAction action)
    {
        if (!OnSelectionChanged.HasDelegate || !HasSelection)
        {
            await Reject(Strings.SelectionNotAccepted);
            return;
        }

        if (!TryReadSelection(action, out var posted))
        {
            await Reject(Strings.InvalidSelection);
            return;
        }

        if (SelectionMode == ESelectionMode.Single && posted.Count > 1)
        {
            await Reject(Strings.SingleSelectionOnly);
            return;
        }

        var keys = new List<object>(posted.Count);
        foreach (var text in posted)
        {
            if (!TryParseKey(text, out var key))
            {
                await Reject(Strings.InvalidSelection);
                return;
            }

            keys.Add(key);
        }

        await OnSelectionChanged.InvokeAsync(new GridSelection(keys));
    }

    // The runtime sends the keys as one JSON array, because a form takes only so many fields.
    private static bool TryReadSelection(EmblazorAction action, out IReadOnlyList<string> keys)
    {
        if (action.Single("e.keys") is not { } json)
        {
            keys = action.All("e.selected");
            return true;
        }

        try
        {
            keys = JsonSerializer.Deserialize<string[]>(json) ?? [];
            return true;
        }
        catch (JsonException)
        {
            keys = [];
            return false;
        }
    }

    private Task Reject(string message)
    {
        PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, message));
        return Task.CompletedTask;
    }

    private void SetRegionItem(bool wanted, TItem? item)
    {
        _hasRegionItem = wanted && item is not null;
        _regionItem = _hasRegionItem ? item : default;
    }

    private string SortHref(EColumnBase<TItem> column, bool currentlyAscending) =>
        Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
        {
            [_query.SortKey] = currentlyAscending ? "-" + column.ColumnName : column.ColumnName,
            [_query.PageKey] = null,
        });

    private (bool Sorted, bool Descending) SortStateOf(EColumnBase<TItem> column)
    {
        var (sortColumn, descending) = ResolveSort();
        return (sortColumn == column, descending);
    }

    /// <summary>Query values the filter form must carry along, so filtering keeps everything else in the URL.</summary>
    private IEnumerable<KeyValuePair<string, string>> PreservedQuery()
    {
        var uri = Navigation.Uri;
        var queryStart = uri.IndexOf('?');
        if (queryStart < 0)
        {
            yield break;
        }

        var filterPrefix = _query.Prefix + "q.";
        foreach (var (key, values) in QueryHelpers.ParseQuery(uri[queryStart..]))
        {
            if (key == _query.PageKey || key.StartsWith(filterPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var value in values)
            {
                yield return new(key, value ?? "");
            }
        }
    }

    private string Summary()
    {
        if (IsLoading)
        {
            return "";
        }

        if (!IsClientMode && PageSize is { } size && _totalItems > 1)
        {
            var first = (_page - 1) * size + 1;
            var last = first + _rows.Count - 1;
            return string.Format(CultureInfo.CurrentCulture, Strings.RowRange, first, last, _totalItems);
        }

        var shown = _filteredOut.Count(hidden => !hidden);
        var one = _totalItems == 1;
        return shown == _totalItems || !IsClientMode
            ? string.Format(CultureInfo.CurrentCulture, one ? Strings.OneRow : Strings.RowCount, _totalItems)
            : string.Format(CultureInfo.CurrentCulture, one ? Strings.OneRowShown : Strings.RowsShown, shown, _totalItems);
    }

    private static string? AlignName(ColumnAlign align) => align switch
    {
        ColumnAlign.Center => "center",
        ColumnAlign.End => "end",
        _ => null,
    };

    private sealed record GridCellResult(string Display, string? Value, string? Sort);
}
