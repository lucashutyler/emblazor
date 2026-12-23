using System.Linq.Expressions;
using Emblazor.Binding;

namespace Emblazor;

/// <summary>A grid column that renders any content. Give it <see cref="SortBy"/> to make it sortable or filterable.</summary>
public sealed class ETemplateColumn<TItem> : EColumnBase<TItem>
{
    private Func<TItem, object?>? _sortValue;
    private LambdaExpression? _sortExpression;

    /// <summary>What each cell of the column shows for its item.</summary>
    [Parameter, EditorRequired] public RenderFragment<TItem> ChildContent { get; set; } = default!;

    /// <summary>The column's name in URLs and saved layouts. Defaults to <see cref="EColumnBase{TItem}.Title"/>.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>The value this column sorts and filters by, e.g. <c>p => p.LastName</c>. Must be translatable by your LINQ provider.</summary>
    [Parameter] public Expression<Func<TItem, object?>>? SortBy { get; set; }

    internal override string ColumnName => Name ?? Slug(Title ?? "");

    internal override string? HeaderText => Title ?? (Sortable ? Name : null);

    internal override bool CanSort => Sortable && SortBy is not null;

    internal override bool CanFilter => Filterable && SortBy is not null;

    internal override bool HasTemplate => true;

    internal override string SortType => _sortExpression is null ? "text" : SortTypeFor(_sortExpression.ReturnType);

    internal override Type? FilterType =>
        _sortExpression is null ? null : Nullable.GetUnderlyingType(_sortExpression.ReturnType) ?? _sortExpression.ReturnType;

    internal override object? FilterValue(TItem item) => _sortValue?.Invoke(item);

    protected override void OnParametersSet()
    {
        if (string.IsNullOrEmpty(ColumnName))
        {
            throw new InvalidOperationException("An ETemplateColumn needs a Title or a Name, so its sort, filter and layout state can find it again.");
        }

        if ((Sortable || Filterable) && SortBy is null)
        {
            throw new InvalidOperationException($"The '{ColumnName}' template column is Sortable or Filterable, so it needs SortBy to say which value to use.");
        }

        if (SortBy is not null && _sortExpression is null)
        {
            _sortExpression = GridExpressions.Unboxed(SortBy);
            _sortValue = ValueAccessor.Getter(SortBy);
        }
    }

    internal override RenderFragment CellContent(TItem item) => ChildContent(item);

    internal override string DisplayText(TItem item) => _sortValue is null ? "" : FormatDisplay(_sortValue(item));

    internal override string? SortValue(TItem item) => _sortValue is null ? null : SortValueOf(_sortValue(item));

    internal override IQueryable<TItem> ApplySort(IQueryable<TItem> source, bool descending, bool thenBy) =>
        GridExpressions.Sort(source, _sortExpression!, descending, thenBy);

    internal override IQueryable<TItem> ApplyFilter(IQueryable<TItem> source, string term) =>
        GridExpressions.Filter(source, _sortExpression!, term, Strings);

    internal override string FormatDisplay(object? value) => ValueConverter.ToDisplay(value, null, Strings);
}
