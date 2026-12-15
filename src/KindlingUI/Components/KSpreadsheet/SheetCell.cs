using System.Text.Json;
using System.Text.Json.Serialization;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// A cell's content and format. <see cref="Value"/> is a string, a double, a bool or null; for a formula cell it's
/// the last result a browser calculated, which can be out of date (the server never evaluates formulas).
/// </summary>
[JsonConverter(typeof(SheetCellConverter))]
public sealed record SheetCell
{
    private readonly object? _value;

    public object? Value
    {
        get => _value;
        init => _value = value switch
        {
            null or string or bool => value,
            double number when double.IsFinite(number) => number,
            int or long or decimal or float or short or byte => Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture),
            _ => throw new ArgumentException($"A cell holds a string, a finite number, a bool or null, not {value.GetType().Name}.", nameof(value)),
        };
    }

    /// <summary>The formula, starting with <c>=</c>, with its references stored as row and column ids in braces.</summary>
    public string? Formula { get; init; }

    /// <summary>The formula's error, such as <c>#DIV/0!</c>, instead of a <see cref="Value"/>.</summary>
    public string? Error { get; init; }

    public SheetCellFormat? Format { get; init; }

    [JsonIgnore]
    public bool IsEmpty => Value is null && Formula is null && Error is null && Format is null;
}

/// <summary>How a cell looks. Every property is optional.</summary>
public sealed record SheetCellFormat
{
    public bool? Bold { get; init; }

    public bool? Italic { get; init; }

    public bool? Underline { get; init; }

    public SheetCellAlign? Align { get; init; }

    /// <summary>The kind of number, such as a currency or a percentage.</summary>
    public SheetNumberFormat? Number { get; init; }

    /// <summary>Digits after the decimal separator, 0 to 10.</summary>
    public int? Decimals { get; init; }

    /// <summary>The text color, as <c>#rrggbb</c>.</summary>
    public string? Color { get; init; }

    /// <summary>The background color, as <c>#rrggbb</c>.</summary>
    public string? Fill { get; init; }

    internal bool IsValid =>
        Decimals is null or (>= 0 and <= 10) && (Align is not { } align || Enum.IsDefined(align)) && (Number is not { } number || Enum.IsDefined(number)) && (Color is null || DocumentJson.IsColor(Color)) && (Fill is null || DocumentJson.IsColor(Fill));

    internal SheetCellFormat? OrNullIfEmpty() => this == new SheetCellFormat() ? null : this;
}

public enum SheetCellAlign
{
    Left,
    Center,
    Right,
}

public enum SheetNumberFormat
{
    Number,
    Currency,
    Percent,
    Date,
}

/// <summary>A plain value travels as itself; anything more as <c>{"v":…,"f":…,"e":…,"s":…}</c>, so plain sheets stay small.</summary>
internal sealed class SheetCellConverter : JsonConverter<SheetCell>
{
    public override bool HandleNull => true;

    public override SheetCell Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            return new SheetCell { Value = ReadScalar(ref reader) };
        }

        object? value = null;
        string? formula = null, error = null;
        SheetCellFormat? format = null;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString();
            reader.Read();
            switch (name)
            {
                case "v": value = ReadScalar(ref reader); break;
                case "f": formula = ReadText(ref reader, DocumentLimits.MaxTextLength); break;
                case "e": error = ReadText(ref reader, 20); break;
                case "s": format = JsonSerializer.Deserialize<SheetCellFormat>(ref reader, options); break;
                default: throw new JsonException($"A cell has no '{name}'.");
            }
        }

        if (format is { IsValid: false } || (formula is not null && !formula.StartsWith('=')))
        {
            throw new JsonException("The cell's format or formula isn't valid.");
        }

        return new SheetCell { Value = value, Formula = formula, Error = error, Format = format };
    }

    public override void Write(Utf8JsonWriter writer, SheetCell value, JsonSerializerOptions options)
    {
        if (value.Formula is null && value.Error is null && value.Format is null)
        {
            WriteScalar(writer, value.Value);
            return;
        }

        writer.WriteStartObject();
        if (value.Value is not null)
        {
            writer.WritePropertyName("v");
            WriteScalar(writer, value.Value);
        }

        if (value.Formula is not null)
        {
            writer.WriteString("f", value.Formula);
        }

        if (value.Error is not null)
        {
            writer.WriteString("e", value.Error);
        }

        if (value.Format is not null)
        {
            writer.WritePropertyName("s");
            JsonSerializer.Serialize(writer, value.Format, options);
        }

        writer.WriteEndObject();
    }

    private static object? ReadScalar(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.Null => null,
        JsonTokenType.True => true,
        JsonTokenType.False => false,
        JsonTokenType.Number when reader.TryGetDouble(out var number) && double.IsFinite(number) => number,
        JsonTokenType.String => ReadText(ref reader, DocumentLimits.MaxTextLength),
        _ => throw new JsonException("A cell's value is text, a number, true, false or null."),
    };

    private static string ReadText(ref Utf8JsonReader reader, int maxLength)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString()! : throw new JsonException("Expected text.");
        return text.Length <= maxLength ? text : throw new JsonException("The text is too long.");
    }

    private static void WriteScalar(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null: writer.WriteNullValue(); break;
            case bool b: writer.WriteBooleanValue(b); break;
            case double d: writer.WriteNumberValue(d); break;
            case string s: writer.WriteStringValue(s); break;
        }
    }
}
