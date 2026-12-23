using System.Globalization;
using System.Linq.Expressions;
using Emblazor.Binding;

namespace Emblazor;

/// <summary>A grid column bound to a property. Sorting, filtering, editing and formatting all come from <see cref="Property"/>.</summary>
public sealed class EColumn<TItem, TValue> : EColumnBase<TItem>, IGridEditor
{
    private MemberPath<TItem, TValue> _path = default!;

    /// <summary>The property shown in this column, e.g. <c>p => p.Name</c> or <c>p => p.Address.City</c>.</summary>
    [Parameter, EditorRequired] public Expression<Func<TItem, TValue>> Property { get; set; } = default!;

    /// <summary>A .NET format string for the value, e.g. <c>yyyy-MM-dd</c> or <c>C2</c>.</summary>
    [Parameter] public string? Format { get; set; }

    /// <summary>Lets people edit the value in place. Edits arrive in the grid's <c>OnRowUpdated</c>.</summary>
    [Parameter] public bool Editable { get; set; }

    /// <summary>
    /// Custom cell content. The value still drives sorting, filtering and editing; after an edit, the grid
    /// re-renders the row on the server so the template shows the new value.
    /// </summary>
    [Parameter] public RenderFragment<TItem>? ChildContent { get; set; }

    internal override string ColumnName => _path.Name;

    internal override string? HeaderText => Title ?? _path.Metadata.Label;

    internal override bool IsEditable => Editable;

    internal override bool HasTemplate => ChildContent is not null;

    internal override bool CanFilter => Filterable;

    internal override string SortType => SortTypeFor(typeof(TValue));

    internal override ColumnAlign EffectiveAlign => Align ?? (IsNumeric ? ColumnAlign.End : ColumnAlign.Start);

    private bool IsNumeric => !UnderlyingType.IsEnum && Type.GetTypeCode(UnderlyingType) is >= TypeCode.SByte and <= TypeCode.Decimal;

    string IGridEditor.Kind => UnderlyingType == typeof(bool) ? "checkbox"
        : UnderlyingType.IsEnum ? "select"
        : _path.Metadata.IsMultiline ? "textarea"
        : "input";

    string IGridEditor.InputType => _path.Metadata.InputType ?? FieldMetadata.InputTypeFor(typeof(TValue));

    string? IGridEditor.Step => FieldMetadata.StepFor(typeof(TValue));

    IReadOnlyDictionary<string, object> IGridEditor.Constraints => _path.Metadata.Constraints;

    IEnumerable<(string Value, string Text, string? Sort)> IGridEditor.Options => UnderlyingType.IsEnum
        ? Enum.GetValues(UnderlyingType).Cast<Enum>().Select(e => (e.ToString(), EnumText.Display(e), SortValueOf(e)))
        : [];

    string? IGridEditor.NumberFormat => IsNumeric ? IntlNumberFormat.For(Format, UnderlyingType, CultureInfo.CurrentCulture) : null;

    bool IGridEditor.AllowsEmpty => IsNullable && !_path.Metadata.IsRequired;

    internal Type UnderlyingType => Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);

    internal bool IsNullable => default(TValue) is null;

    protected override void OnParametersSet()
    {
        _path = MemberPath<TItem, TValue>.Parse(Property);
        if (Editable && _path.Setter is null)
        {
            throw new InvalidOperationException($"The '{_path.Name}' column is Editable, but {typeof(TItem).Name}.{_path.Name} has no public setter.");
        }
    }

    internal override RenderFragment CellContent(TItem item) =>
        ChildContent is not null ? ChildContent(item) : builder => builder.AddContent(0, DisplayText(item));

    internal override string DisplayText(TItem item) => FormatDisplay(_path.Getter(item));

    internal override string? SortValue(TItem item) => SortValueOf(_path.Getter(item));

    internal override Type? FilterType => UnderlyingType;

    internal override string? FilterFormat => Format;

    internal override object? FilterValue(TItem item) => _path.Getter(item);

    internal override string? RawValue(TItem item) => ValueConverter.ToInputValue(_path.Getter(item));

    internal override IQueryable<TItem> ApplySort(IQueryable<TItem> source, bool descending, bool thenBy) =>
        GridExpressions.Sort(source, Property, descending, thenBy);

    internal override IQueryable<TItem> ApplyFilter(IQueryable<TItem> source, string term) =>
        GridExpressions.Filter(source, Property, term, Strings, Format);

    internal override bool TryConvert(string? input, out object? value) => ValueConverter.TryConvert(input, typeof(TValue), out value);

    internal override IReadOnlyList<string> Validate(object? value, object? instance = null, IServiceProvider? services = null, Action? needsInstance = null) =>
        _path.Metadata.Validate(value, instance, services, needsInstance);

    internal override object? GetValue(TItem item) => _path.Getter(item);

    internal override void SetValue(TItem item, object? value) => _path.Setter!(item, (TValue)value!);

    internal override string FormatDisplay(object? value) => ValueConverter.ToDisplay(value, Format, Strings);
}
