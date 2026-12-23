using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Emblazor.Binding;

namespace Emblazor;

/// <summary>
/// An inline edit of one row. <see cref="Values"/> holds only fields of editable columns, already converted to
/// their property types and validated against their DataAnnotations. Load the item by <see cref="Key"/>, call
/// <see cref="ApplyTo"/>, and save. Add errors to reject the edit; the cell keeps the user's input.
/// </summary>
public sealed record RowUpdate<TItem>
{
    private readonly IReadOnlyDictionary<string, object?> _values;
    private readonly IReadOnlyDictionary<string, EColumnBase<TItem>> _columns;
    private readonly IServiceProvider? _services;
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);
    private string? _unchecked;

    internal RowUpdate(
        object key, IReadOnlyDictionary<string, object?> values, IReadOnlyDictionary<string, object?> originalValues,
        IReadOnlyDictionary<string, EColumnBase<TItem>> columns, string? uncheckedField, IServiceProvider? services)
    {
        Key = key;
        _values = values;
        OriginalValues = originalValues;
        _columns = columns;
        _unchecked = uncheckedField;
        _services = services;
    }

    /// <summary>The row's key, converted to the type of the grid's <c>ItemKey</c> expression.</summary>
    public object Key { get; }

    /// <summary>
    /// The changed values, keyed by field path (e.g. <c>Name</c> or <c>Address.City</c>). When a field has a
    /// validation rule that reads the whole object, call <see cref="ApplyTo"/> first; reading them before throws.
    /// </summary>
    public IReadOnlyDictionary<string, object?> Values => _unchecked is null
        ? _values
        : throw new InvalidOperationException(
            $"'{_unchecked}' has a validation rule that reads the whole object, which only ApplyTo can check. Call ApplyTo before reading the values.");

    /// <summary>
    /// What the changed fields held when the edit began, as the page showed them, keyed like <see cref="Values"/>:
    /// compare them with the stored item to notice that someone else changed it meanwhile. They come from the
    /// browser, date-times to the minute.
    /// </summary>
    public IReadOnlyDictionary<string, object?> OriginalValues { get; }

    public bool HasErrors => _errors.Count > 0;

    internal IReadOnlyDictionary<string, List<string>> Errors => _errors;

    /// <summary>The item passed to <see cref="ApplyTo"/>; the grid re-renders that row when a column needs a server template.</summary>
    internal TItem? AppliedItem { get; private set; }

    internal bool WasApplied { get; private set; }

    /// <summary>
    /// Copies the changed values onto <paramref name="item"/>, then validates them against it: property rules
    /// that need the object (such as [Compare]), rules on the class and <see cref="IValidatableObject"/>. Failures
    /// are added as errors and the item is put back as it was.
    /// </summary>
    /// <returns>False when the edit is rejected, so there is nothing to save.</returns>
    public bool ApplyTo(TItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var previous = _values.Keys.ToDictionary(field => field, field => _columns[field].GetValue(item));
        foreach (var (field, value) in _values)
        {
            _columns[field].SetValue(item, value);
        }

        RowValidation.Validate(item!, _values, _columns, _services, AddError);
        _unchecked = null;
        if (HasErrors)
        {
            foreach (var (field, value) in previous)
            {
                _columns[field].SetValue(item, value);
            }

            return false;
        }

        AppliedItem = item;
        WasApplied = true;
        return true;
    }

    public bool TryGetValue<TValue>(Expression<Func<TItem, TValue>> field, out TValue? value) =>
        TryGet(Values, field, out value);

    /// <summary>The value the field held when the edit began, if it's one of the changed fields.</summary>
    public bool TryGetOriginalValue<TValue>(Expression<Func<TItem, TValue>> field, out TValue? value) =>
        TryGet(OriginalValues, field, out value);

    private static bool TryGet<TValue>(IReadOnlyDictionary<string, object?> values, Expression<Func<TItem, TValue>> field, out TValue? value)
    {
        if (values.TryGetValue(MemberPath<TItem, TValue>.Parse(field).Name, out var boxed))
        {
            value = (TValue?)boxed;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Rejects the edit with a message shown on the field's cell.</summary>
    public void AddError<TValue>(Expression<Func<TItem, TValue>> field, string message) =>
        AddError(MemberPath<TItem, TValue>.Parse(field).Name, message);

    public void AddError(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            _errors[field] = messages = [];
        }

        messages.Add(message);
    }

    /// <summary>Rejects the edit with a message that isn't about one field.</summary>
    public void AddError(string message) => AddError("", message);
}
