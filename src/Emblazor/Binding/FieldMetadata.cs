using System.Collections.Concurrent;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace Emblazor.Binding;

/// <summary>
/// What Emblazor learns from a property's attributes: its display name, the native constraint attributes
/// that let the browser validate before posting, and server-side validation of a single value.
/// </summary>
internal sealed class FieldMetadata
{
    private static readonly ConcurrentDictionary<PropertyInfo, FieldMetadata> Cache = new();

    private readonly ValidationAttribute[] _validators;
    private readonly DisplayAttribute? _display;
    private readonly DisplayNameAttribute? _displayName;

    private FieldMetadata(PropertyInfo property)
    {
        Property = property;
        _display = property.GetCustomAttribute<DisplayAttribute>();
        _displayName = property.GetCustomAttribute<DisplayNameAttribute>();
        _validators = property.GetCustomAttributes<ValidationAttribute>(inherit: true).ToArray();
        IsRequired = _validators.OfType<RequiredAttribute>().Any();
        Constraints = BuildConstraints(property, _validators);
        InputType = BuildInputType(property, _validators);
    }

    public PropertyInfo Property { get; }

    /// <summary>From [Display(Name)] or [DisplayName]; null when the property has neither.</summary>
    /// <remarks>Read on every call: a localized attribute answers in the current request's UI culture.</remarks>
    public string? DisplayName => _display?.GetName() ?? _displayName?.DisplayName;

    public string Label => DisplayName ?? EnumText.Words(Property.Name);

    public bool IsRequired { get; }

    /// <summary>Native constraint attributes (required, maxlength, min, max, pattern) for the input element.</summary>
    public IReadOnlyDictionary<string, object> Constraints { get; }

    /// <summary>A more specific input type implied by the attributes (email, url, tel, password), if any.</summary>
    public string? InputType { get; }

    public bool IsMultiline => Property.GetCustomAttribute<DataTypeAttribute>()?.DataType == DataType.MultilineText;

    public static FieldMetadata For(PropertyInfo property) => Cache.GetOrAdd(property, static p => new FieldMetadata(p));

    public static FieldMetadata? For(Type owner, string propertyName) =>
        owner.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance) is { } property ? For(property) : null;

    /// <summary>
    /// Validates one value. <paramref name="instance"/> is the object that holds the property, where there is one;
    /// without it, [Compare] is left to object-level validation, and so is a rule that turns out to read the
    /// object, which <paramref name="needsInstance"/> reports.
    /// </summary>
    public IReadOnlyList<string> Validate(object? value, object? instance = null, IServiceProvider? services = null, Action? needsInstance = null)
    {
        if (_validators.Length == 0)
        {
            return [];
        }

        var context = new ValidationContext(instance ?? new object(), services, items: null)
        {
            MemberName = Property.Name,
            DisplayName = Label,
        };

        var errors = new List<string>();
        foreach (var validator in _validators)
        {
            if (instance is null && validator is CompareAttribute)
            {
                continue;
            }

            try
            {
                if (validator.GetValidationResult(value, context) is { ErrorMessage: { } message })
                {
                    errors.Add(message);
                }
            }
            catch (Exception ex) when (instance is null && ex is InvalidCastException or NullReferenceException)
            {
                needsInstance?.Invoke();
            }
        }

        return errors;
    }

    private static Dictionary<string, object> BuildConstraints(PropertyInfo property, ValidationAttribute[] validators)
    {
        var attributes = new Dictionary<string, object>(StringComparer.Ordinal);
        var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        foreach (var validator in validators)
        {
            switch (validator)
            {
                case RequiredAttribute when type != typeof(bool):
                    attributes["required"] = true;
                    break;
                case StringLengthAttribute length:
                    attributes["maxlength"] = length.MaximumLength;
                    if (length.MinimumLength > 0)
                    {
                        attributes["minlength"] = length.MinimumLength;
                    }

                    break;
                case MaxLengthAttribute max when type == typeof(string) && max.Length > 0:
                    attributes["maxlength"] = max.Length;
                    break;
                case MinLengthAttribute min when type == typeof(string):
                    attributes["minlength"] = min.Length;
                    break;
                case RangeAttribute range:
                    if (ValueConverter.ToInputValue(ConvertBound(range.Minimum, type)) is { } minimum)
                    {
                        attributes["min"] = minimum;
                    }

                    if (ValueConverter.ToInputValue(ConvertBound(range.Maximum, type)) is { } maximum)
                    {
                        attributes["max"] = maximum;
                    }

                    break;
                case RegularExpressionAttribute regex:
                    attributes["pattern"] = regex.Pattern;
                    break;
            }
        }

        return attributes;
    }

    private static object? ConvertBound(object bound, Type type)
    {
        if (bound.GetType() == type || bound is IConvertible && type.IsPrimitive)
        {
            return bound;
        }

        return bound is string text && ValueConverter.TryConvert(text, type, out var converted) ? converted : bound;
    }

    private static string? BuildInputType(PropertyInfo property, ValidationAttribute[] validators)
    {
        foreach (var validator in validators)
        {
            switch (validator)
            {
                case EmailAddressAttribute:
                    return "email";
                case UrlAttribute:
                    return "url";
                case PhoneAttribute:
                    return "tel";
            }
        }

        return property.GetCustomAttribute<DataTypeAttribute>()?.DataType switch
        {
            DataType.EmailAddress => "email",
            DataType.Url or DataType.ImageUrl => "url",
            DataType.PhoneNumber => "tel",
            DataType.Password => "password",
            DataType.Date => "date",
            DataType.Time => "time",
            DataType.DateTime => "datetime-local",
            _ => null,
        };
    }

    /// <summary>The input type a value type naturally maps to.</summary>
    public static string InputTypeFor(Type valueType)
    {
        var type = Nullable.GetUnderlyingType(valueType) ?? valueType;
        if (type == typeof(DateOnly))
        {
            return "date";
        }

        if (type == typeof(TimeOnly) || type == typeof(TimeSpan))
        {
            return "time";
        }

        if (type == typeof(DateTime) || type == typeof(DateTimeOffset))
        {
            return "datetime-local";
        }

        if (type == typeof(bool))
        {
            return "checkbox";
        }

        return Type.GetTypeCode(type) switch
        {
            TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
                or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Decimal or TypeCode.Double or TypeCode.Single => "number",
            _ => "text",
        };
    }

    /// <summary>The step attribute for numeric inputs: whole numbers step by 1, everything else is free.</summary>
    public static string? StepFor(Type valueType)
    {
        var type = Nullable.GetUnderlyingType(valueType) ?? valueType;
        return Type.GetTypeCode(type) switch
        {
            TypeCode.Decimal or TypeCode.Double or TypeCode.Single => "any",
            _ => null,
        };
    }

    public static string? FormatBound(object? value) => value switch
    {
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value?.ToString(),
    };
}
