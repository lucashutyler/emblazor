using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Emblazor.Binding;
using Microsoft.Extensions.Options;

namespace Emblazor;

/// <summary>Shared parameters of grid columns. Columns render nothing themselves; they describe the grid.</summary>
public abstract partial class EColumnBase<TItem> : ComponentBase, IDisposable
{
    [CascadingParameter] private EGrid<TItem>? Grid { get; set; }

    [Inject] private IOptions<EmblazorOptions> Options { get; set; } = default!;

    /// <summary>The header text. <see cref="EColumn{TItem, TValue}"/> defaults it from [Display(Name)] or the property name.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Lets people sort by this column: in the browser for loaded rows, on the server when the grid pages.</summary>
    [Parameter] public bool Sortable { get; set; }

    /// <summary>Shows a filter input for this column.</summary>
    [Parameter] public bool Filterable { get; set; }

    /// <summary>Sorts by this column when the URL doesn't say otherwise.</summary>
    [Parameter] public ESortDirection? InitialSort { get; set; }

    /// <summary>Text alignment. Numbers default to the end.</summary>
    [Parameter] public ColumnAlign? Align { get; set; }

    /// <summary>A CSS width for the column, e.g. <c>12rem</c>.</summary>
    [Parameter] public string? Width { get; set; }

    /// <summary>False to start hidden; people can show it again from the column picker.</summary>
    [Parameter] public bool Visible { get; set; } = true;

    /// <summary>Extra classes for this column's cells.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Extra classes for this column's header cell.</summary>
    [Parameter] public string? HeaderClass { get; set; }

    private protected EmblazorStrings Strings => Options.Value.Strings;

    /// <summary>The column's name in URLs, posted edits and saved layouts.</summary>
    internal abstract string ColumnName { get; }

    internal abstract string? HeaderText { get; }

    internal virtual bool CanSort => Sortable;

    internal virtual bool CanFilter => false;

    internal virtual bool IsEditable => false;

    internal virtual bool HasTemplate => false;

    /// <summary>How the browser compares sort values: <c>number</c>, <c>date</c> (ISO text) or <c>text</c>.</summary>
    internal virtual string SortType => "text";

    internal virtual ColumnAlign EffectiveAlign => Align ?? ColumnAlign.Start;

    internal abstract RenderFragment CellContent(TItem item);

    /// <summary>The text a person reads in the cell; loaded rows are filtered on it, as the browser does.</summary>
    internal abstract string DisplayText(TItem item);

    internal virtual string? SortValue(TItem item) => null;

    /// <summary>The type and value a filter compares, when it's a number or date column.</summary>
    internal virtual Type? FilterType => null;

    internal virtual string? FilterFormat => null;

    internal virtual object? FilterValue(TItem item) => null;

    private bool IsRanged => FilterType is { } type && (GridFilterTerm.IsNumber(type) || GridFilterTerm.IsDate(type));

    /// <summary>Whether a loaded row passes this column's filter, the same way the browser decides it.</summary>
    internal Func<TItem, bool> Matcher(string term)
    {
        if (!IsRanged)
        {
            return item => DisplayText(item).Contains(term, StringComparison.CurrentCultureIgnoreCase);
        }

        var ranges = GridFilterTerm.Parse(term, FilterType!, FilterFormat)!;
        return item => DisplayText(item).Equals(term, StringComparison.CurrentCultureIgnoreCase)
            || ranges.Any(range => range.Contains(FilterValue(item)));
    }

    /// <summary>The value the browser compares a typed number or date with.</summary>
    internal string? MatchValue(TItem item)
    {
        if (!IsRanged)
        {
            return null;
        }

        var value = FilterValue(item);
        if (value is null)
        {
            return "";
        }

        var invariant = CultureInfo.InvariantCulture;
        return value switch
        {
            DateOnly date => date.ToString("yyyy-MM-dd", invariant),
            DateTime time => time.ToString("yyyy-MM-ddTHH:mm:ss", invariant),
            DateTimeOffset time => time.ToString("yyyy-MM-ddTHH:mm:ss", invariant),
            _ => GridFilterTerm.Shown(value, FilterFormat) is { } shown
                ? string.Create(invariant, $"{value}|{shown}")
                : Convert.ToString(value, invariant),
        };
    }

    /// <summary>How the browser reads a term typed for this column, as JSON. Null when it compares text.</summary>
    internal string? FilterSyntax()
    {
        if (!IsRanged)
        {
            return null;
        }

        var culture = CultureInfo.CurrentCulture;
        if (GridFilterTerm.IsDate(FilterType!))
        {
            var pattern = culture.DateTimeFormat.ShortDatePattern;
            var order = new string([.. "dMy".OrderBy(part => pattern.IndexOf(part, StringComparison.Ordinal))]);
            return JsonSerializer.Serialize(new { kind = "date", order = order.ToLowerInvariant() });
        }

        var numbers = culture.NumberFormat;
        return JsonSerializer.Serialize(new
        {
            kind = "number",
            @decimal = numbers.NumberDecimalSeparator,
            group = numbers.NumberGroupSeparator,
            currency = numbers.CurrencySymbol,
            percent = numbers.PercentSymbol,
        });
    }

    /// <summary>The cell's raw value for editors and CSV export.</summary>
    internal virtual string? RawValue(TItem item) => null;

    internal virtual IQueryable<TItem> ApplySort(IQueryable<TItem> source, bool descending, bool thenBy) => source;

    internal virtual IQueryable<TItem> ApplyFilter(IQueryable<TItem> source, string term) => source;

    internal virtual bool TryConvert(string? input, out object? value)
    {
        value = null;
        return false;
    }

    internal virtual IReadOnlyList<string> Validate(object? value, object? instance = null, IServiceProvider? services = null, Action? needsInstance = null) => [];

    internal virtual object? GetValue(TItem item) => null;

    internal virtual void SetValue(TItem item, object? value) =>
        throw new InvalidOperationException($"The '{ColumnName}' column isn't editable.");

    internal abstract string FormatDisplay(object? value);

    protected override void OnInitialized()
    {
        if (Grid is null)
        {
            throw new InvalidOperationException($"{GetType().Name.Split('`')[0]} must be placed inside an EGrid.");
        }

        Grid.AddColumn(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Grid?.RemoveColumn(this);

    internal static string Slug(string text) => SlugPattern().Replace(text.Trim(), "-").Trim('-');

    private protected static string SortTypeFor(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum || type == typeof(bool) || type == typeof(TimeSpan))
        {
            return "number";
        }

        if (type == typeof(DateOnly) || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(TimeOnly))
        {
            return "date";
        }

        return Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal ? "number" : "text";
    }

    /// <summary>A value the browser can compare: invariant numbers and ISO dates. Null when the text sorts fine as it is.</summary>
    internal static string? SortValueOf(object? value) => value switch
    {
        null => "",
        string => null,
        bool b => b ? "1" : "0",
        Enum e => Convert.ToInt64(e, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
        TimeSpan span => span.Ticks.ToString(CultureInfo.InvariantCulture),
        _ => ValueConverter.ToInputValue(value),
    };

    [GeneratedRegex("[^A-Za-z0-9_]+")]
    private static partial Regex SlugPattern();
}
