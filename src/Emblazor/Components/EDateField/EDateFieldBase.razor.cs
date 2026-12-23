using System.Globalization;
using Emblazor.Binding;
using Emblazor.Theming;
using Microsoft.Extensions.Primitives;

namespace Emblazor;

/// <summary>
/// What <see cref="EDateField{TValue}"/>, <see cref="EDateTimeField{TValue}"/> and <see cref="ETimeField{TValue}"/>
/// share: a native date or time input whose value is shown and posted in invariant ISO form.
/// </summary>
public abstract partial class EDateFieldBase<TValue>
{
    /// <summary>Extra classes per slot, added to the theme's.</summary>
    [Parameter] public DateFieldClasses? Classes { get; set; }

    /// <summary>Shows a value people can focus and copy but not change. The server ignores a posted value too.</summary>
    [Parameter] public bool ReadOnly { get; set; }

    private protected override bool IsReadOnly => ReadOnly;

    /// <summary>The native input type: date, datetime-local or time.</summary>
    private protected abstract string InputType { get; }

    /// <summary>The formats the native input posts. Anything else is rejected, even if it would convert.</summary>
    private protected abstract string[] PostedFormats { get; }

    private protected abstract Type[] SupportedTypes { get; }

    /// <summary>The component's Min parameter in the input's format; null when it isn't set.</summary>
    private protected abstract string? MinText { get; }

    /// <summary>The component's Max parameter in the input's format; null when it isn't set.</summary>
    private protected abstract string? MaxText { get; }

    private string? SaveButtonClass => Css.Join(Theme.Button.Root, Theme.Button.Secondary, Theme.Button.Small);

    private IReadOnlyDictionary<string, object> BoundedAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(InputAttributes, StringComparer.OrdinalIgnoreCase);
            SetBound(attributes, "min", MinText);
            SetBound(attributes, "max", MaxText);
            return attributes;
        }
    }

    protected override void OnInitialized()
    {
        var type = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);
        if (!SupportedTypes.Contains(type))
        {
            throw new InvalidOperationException($"{ComponentName} can't edit {typeof(TValue).Name}. Bind {string.Join(", ", SupportedTypes.Select(t => t.Name))} or a nullable form of one.");
        }

        base.OnInitialized();
    }

    // Both sides are in the input's fixed-width ISO format, so they order as text.
    private protected override string? OutOfBounds(TValue value)
    {
        var text = FormatValue(value)!;
        var (min, max) = (MinText, MaxText);
        var early = min is not null && string.CompareOrdinal(text, min) < 0;
        var late = max is not null && string.CompareOrdinal(text, max) > 0;

        // A time range that ends before it starts wraps past midnight, as the native input reads it.
        if (InputType == "time" && min is not null && max is not null && string.CompareOrdinal(min, max) > 0)
        {
            return early && late ? string.Format(CultureInfo.CurrentCulture, Strings.ValueBetween, Display(min), Display(max)) : null;
        }

        if (early)
        {
            return string.Format(CultureInfo.CurrentCulture, Strings.EarliestValue, Display(min!));
        }

        return late ? string.Format(CultureInfo.CurrentCulture, Strings.LatestValue, Display(max!)) : null;
    }

    private string Display(string bound)
    {
        var format = InputType switch { "date" => "d", "time" => "t", _ => "g" };
        return DateTime.Parse(bound, CultureInfo.InvariantCulture).ToString(format, CultureInfo.CurrentCulture);
    }

    protected override bool TryParse(StringValues posted, out TValue? value, out string? error)
    {
        var input = posted.Count > 0 ? posted[0] : null;
        if (string.IsNullOrEmpty(input) || DateTime.TryParseExact(input, PostedFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            return base.TryParse(posted, out value, out error);
        }

        value = default;
        error = Strings.InvalidValue;
        return false;
    }

    private void SetBound(Dictionary<string, object> attributes, string name, string? explicitBound)
    {
        if (explicitBound is not null)
        {
            attributes[name] = explicitBound;
            return;
        }

        // [Range] bounds come in the generic input format, where a midnight DateTime is a bare date; a
        // datetime-local input ignores a bound that isn't in its own format.
        if (attributes.GetValueOrDefault(name) is string fromRange
            && ValueConverter.TryConvert<TValue>(fromRange, out var bound)
            && FormatValue(bound) is { } formatted)
        {
            attributes[name] = formatted;
        }
    }
}
