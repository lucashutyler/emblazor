using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace Emblazor.Binding;

/// <summary>
/// Converts posted strings to a declared field type and back. Posted values are untrusted, so anything that
/// doesn't convert cleanly is rejected. Inputs post invariant formats (ISO dates, '.' decimals), so parsing
/// is culture-invariant; display formatting uses the current culture. Other types convert through
/// <see cref="IParsable{TSelf}"/> or else a <see cref="TypeConverter"/>, and must read back what they write.
/// </summary>
internal static class ValueConverter
{
    public static bool TryConvert(string? input, Type targetType, out object? value)
    {
        value = null;
        var underlying = Nullable.GetUnderlyingType(targetType);
        var isNullable = underlying is not null || !targetType.IsValueType;
        var type = underlying ?? targetType;

        if (type == typeof(string))
        {
            value = input ?? "";
            return true;
        }

        if (string.IsNullOrEmpty(input))
        {
            if (type == typeof(bool))
            {
                value = isNullable && underlying is not null ? null : false;
                return true;
            }

            return isNullable;
        }

        var invariant = CultureInfo.InvariantCulture;
        if (type.IsEnum)
        {
            if (Enum.TryParse(type, input, ignoreCase: true, out var parsed) && IsDefined(type, (Enum)parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Boolean:
                return TryParseBool(input, out value);
            case TypeCode.Char:
                return Assign(input.Length == 1, input.Length == 1 ? input[0] : default, out value);
            case TypeCode.Int32:
                return Assign(int.TryParse(input, NumberStyles.Integer, invariant, out var i32), i32, out value);
            case TypeCode.Int64:
                return Assign(long.TryParse(input, NumberStyles.Integer, invariant, out var i64), i64, out value);
            case TypeCode.Int16:
                return Assign(short.TryParse(input, NumberStyles.Integer, invariant, out var i16), i16, out value);
            case TypeCode.Byte:
                return Assign(byte.TryParse(input, NumberStyles.Integer, invariant, out var u8), u8, out value);
            case TypeCode.SByte:
                return Assign(sbyte.TryParse(input, NumberStyles.Integer, invariant, out var i8), i8, out value);
            case TypeCode.UInt16:
                return Assign(ushort.TryParse(input, NumberStyles.Integer, invariant, out var u16), u16, out value);
            case TypeCode.UInt32:
                return Assign(uint.TryParse(input, NumberStyles.Integer, invariant, out var u32), u32, out value);
            case TypeCode.UInt64:
                return Assign(ulong.TryParse(input, NumberStyles.Integer, invariant, out var u64), u64, out value);
            case TypeCode.Decimal:
                return Assign(decimal.TryParse(input, NumberStyles.Number & ~NumberStyles.AllowThousands, invariant, out var dec), dec, out value);
            case TypeCode.Double:
                return Assign(double.TryParse(input, NumberStyles.Float, invariant, out var dbl) && double.IsFinite(dbl), dbl, out value);
            case TypeCode.Single:
                return Assign(float.TryParse(input, NumberStyles.Float, invariant, out var flt) && float.IsFinite(flt), flt, out value);
            case TypeCode.DateTime:
                return Assign(DateTime.TryParse(input, invariant, DateTimeStyles.None, out var dateTime), dateTime, out value);
        }

        if (type == typeof(DateOnly))
        {
            return Assign(DateOnly.TryParse(input, invariant, out var date), date, out value);
        }

        if (type == typeof(TimeOnly))
        {
            return Assign(TimeOnly.TryParse(input, invariant, out var time), time, out value);
        }

        if (type == typeof(DateTimeOffset))
        {
            return Assign(DateTimeOffset.TryParse(input, invariant, DateTimeStyles.AssumeLocal, out var offset), offset, out value);
        }

        if (type == typeof(TimeSpan))
        {
            return Assign(TimeSpan.TryParse(input, invariant, out var span), span, out value);
        }

        if (type == typeof(Guid))
        {
            return Assign(Guid.TryParse(input, out var guid), guid, out value);
        }

        return ParserFor(type) is { } parse && parse(input, out value);
    }

    /// <summary>Whether some posted string can become a value of this type.</summary>
    public static bool CanConvert(Type targetType)
    {
        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return type.IsEnum || Type.GetTypeCode(type) != TypeCode.Object
            || type == typeof(DateOnly) || type == typeof(TimeOnly) || type == typeof(DateTimeOffset) || type == typeof(TimeSpan) || type == typeof(Guid)
            || ParserFor(type) is not null;
    }

    private delegate bool Parser(string input, out object? value);

    // Keyed by the types components declare, never by anything in a request, so it stays bounded.
    private static readonly ConcurrentDictionary<Type, Parser?> Parsers = new();

    private static Parser? ParserFor(Type type) => Parsers.GetOrAdd(type, static type =>
    {
        if (IsParsable(type))
        {
            return ParsableMethod.MakeGenericMethod(type).CreateDelegate<Parser>();
        }

        var converter = TypeDescriptor.GetConverter(type);
        return converter.CanConvertFrom(typeof(string)) ? FromConverter(converter) : null;
    });

    private static bool IsParsable(Type type) =>
        type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IParsable<>) && i.GenericTypeArguments[0] == type);

    private static readonly MethodInfo ParsableMethod =
        typeof(ValueConverter).GetMethod(nameof(TryParseParsable), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static bool TryParseParsable<T>(string input, out object? value)
        where T : IParsable<T>
    {
        var success = T.TryParse(input, CultureInfo.InvariantCulture, out var parsed);
        value = success ? parsed : null;
        return success;
    }

    private static Parser FromConverter(TypeConverter converter) => (string input, out object? value) =>
    {
        try
        {
            value = converter.ConvertFromInvariantString(input);
            return value is not null;
        }
        catch (Exception)
        {
            // Converters report bad input with whatever they like, some with a bare Exception.
            value = null;
            return false;
        }
    };

    private static bool IsDefined(Type type, Enum value)
    {
        if (!type.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            return Enum.IsDefined(type, value);
        }

        var allowed = Enum.GetValues(type).Cast<Enum>().Aggregate(0UL, (bits, member) => bits | Bits(member));
        return (Bits(value) & ~allowed) == 0;

        static ulong Bits(Enum member) => Convert.GetTypeCode(member) == TypeCode.UInt64
            ? Convert.ToUInt64(member, CultureInfo.InvariantCulture)
            : unchecked((ulong)Convert.ToInt64(member, CultureInfo.InvariantCulture));
    }

    public static bool TryConvert<T>(string? input, [MaybeNullWhen(false)] out T value)
    {
        if (TryConvert(input, typeof(T), out var boxed))
        {
            value = (T)boxed!;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>The value as an HTML input expects it (ISO dates, invariant numbers).</summary>
    public static string? ToInputValue(object? value) => value switch
    {
        null => null,
        string s => s,
        bool b => b ? "true" : "false",
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        TimeOnly t => t.ToString(t.Second == 0 ? "HH:mm" : "HH:mm:ss", CultureInfo.InvariantCulture),
        DateTime dt => dt.TimeOfDay == TimeSpan.Zero && dt.Kind == DateTimeKind.Unspecified
            ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : dt.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
        Enum e => e.ToString(),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => ConverterText(value),
    };

    // A type that converts only through its TypeConverter may have a ToString that the converter can't read.
    private static string? ConverterText(object value)
    {
        var type = value.GetType();
        if (IsParsable(type))
        {
            return value.ToString();
        }

        var converter = TypeDescriptor.GetConverter(type);
        return converter.CanConvertFrom(typeof(string)) ? converter.ConvertToInvariantString(value) : value.ToString();
    }

    /// <summary>The value as it's shown to people, honoring an optional format string and the current culture.</summary>
    public static string ToDisplay(object? value, string? format, EmblazorStrings strings) => value switch
    {
        null => "",
        bool b => b ? strings.Yes : strings.No,
        Enum e => EnumText.Display(e),
        IFormattable f => f.ToString(format, CultureInfo.CurrentCulture),
        _ => value.ToString() ?? "",
    };

    private static bool TryParseBool(string input, out object? value)
    {
        switch (input.ToLowerInvariant())
        {
            case "true" or "on" or "1" or "yes":
                value = true;
                return true;
            case "false" or "off" or "0" or "no":
                value = false;
                return true;
            default:
                value = null;
                return false;
        }
    }

    private static bool Assign<T>(bool success, T parsed, out object? value)
    {
        value = success ? parsed : null;
        return success;
    }
}
