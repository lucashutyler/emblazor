using System.Linq.Expressions;
using KindlingUI.Binding;

namespace KindlingUI;

/// <summary>
/// An inline edit of one row. <see cref="Values"/> holds only fields of editable columns, already converted to
/// their property types and validated against their DataAnnotations. Load the item by <see cref="Key"/>, call
/// <see cref="ApplyTo"/>, and save. Add errors to reject the edit; the cell keeps the user's input.
/// </summary>
public sealed record RowUpdate<TItem>
{
    private readonly IReadOnlyDictionary<string, Action<TItem, object?>> _setters;
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

    internal RowUpdate(object key, IReadOnlyDictionary<string, object?> values, IReadOnlyDictionary<string, Action<TItem, object?>> setters)
    {
        Key = key;
        Values = values;
        _setters = setters;
    }

    /// <summary>The row's key, converted to the type of the grid's <c>Key</c> expression.</summary>
    public object Key { get; }

    /// <summary>The changed values, keyed by field path (e.g. <c>Name</c> or <c>Address.City</c>).</summary>
    public IReadOnlyDictionary<string, object?> Values { get; }

    public bool HasErrors => _errors.Count > 0;

    internal IReadOnlyDictionary<string, List<string>> Errors => _errors;

    /// <summary>The item passed to <see cref="ApplyTo"/>; the grid re-renders that row when a column needs a server template.</summary>
    internal TItem? AppliedItem { get; private set; }

    internal bool WasApplied { get; private set; }

    /// <summary>Copies the changed values onto <paramref name="item"/>.</summary>
    public void ApplyTo(TItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        foreach (var (field, value) in Values)
        {
            _setters[field](item, value);
        }

        AppliedItem = item;
        WasApplied = true;
    }

    public bool TryGetValue<TValue>(Expression<Func<TItem, TValue>> field, out TValue? value)
    {
        if (Values.TryGetValue(MemberPath<TItem, TValue>.Parse(field).Name, out var boxed))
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
