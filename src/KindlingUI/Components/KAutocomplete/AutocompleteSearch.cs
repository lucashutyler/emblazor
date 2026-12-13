using KindlingUI.Binding;

namespace KindlingUI;

/// <summary>
/// A search typed into a <see cref="KAutocomplete{TValue}"/>, passed to its OnSearch handler. Add the matching
/// options; only their values and texts are sent to the browser, as compact JSON.
/// </summary>
/// <remarks>Not generic, so Razor can still infer the autocomplete's value type with a method-group handler.</remarks>
public sealed class AutocompleteSearch
{
    private readonly List<AutocompleteOption> _options = [];
    private readonly Type _valueType;

    internal AutocompleteSearch(string query, Type valueType)
    {
        Query = query;
        _valueType = valueType;
    }

    /// <summary>What the user typed, trimmed.</summary>
    public string Query { get; }

    internal IReadOnlyList<AutocompleteOption> Options => _options;

    /// <summary>Adds an option: a value of the field's value type, and the text the user sees and picks.</summary>
    public void Add(object value, string text)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(text);
        if (!_valueType.IsInstanceOfType(value))
        {
            var expected = Nullable.GetUnderlyingType(_valueType) ?? _valueType;
            throw new ArgumentException($"This autocomplete's options are {expected.Name} values, not {value.GetType().Name}.", nameof(value));
        }

        _options.Add(new AutocompleteOption(ValueConverter.ToInputValue(value) ?? "", text));
    }
}

internal sealed record AutocompleteOption(string Value, string Text);
