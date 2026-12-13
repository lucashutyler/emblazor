using System.Globalization;

namespace KindlingUI;

/// <summary>
/// A date input (<c>type="date"</c>) bound to a <see cref="DateOnly"/>, <see cref="DateTime"/> or
/// <see cref="DateTimeOffset"/>, or a nullable form of one. A DateTimeOffset reads back in the server's time zone.
/// </summary>
public sealed class KDateField<TValue> : KDateFieldBase<TValue>
{
    private const string Format = "yyyy-MM-dd";
    private static readonly string[] Formats = [Format];
    private static readonly Type[] Types = [typeof(DateOnly), typeof(DateTime), typeof(DateTimeOffset)];

    /// <summary>The earliest date people can pick. Overrides [Range]; only [Range] is also checked on the server.</summary>
    [Parameter] public DateOnly? Min { get; set; }

    /// <summary>The latest date people can pick. Overrides [Range]; only [Range] is also checked on the server.</summary>
    [Parameter] public DateOnly? Max { get; set; }

    private protected override string ComponentName => "KDateField";

    private protected override string InputType => "date";

    private protected override string[] PostedFormats => Formats;

    private protected override Type[] SupportedTypes => Types;

    private protected override string? MinText => Min?.ToString(Format, CultureInfo.InvariantCulture);

    private protected override string? MaxText => Max?.ToString(Format, CultureInfo.InvariantCulture);

    protected override string? FormatValue(TValue? value) => value switch
    {
        DateOnly date => date.ToString(Format, CultureInfo.InvariantCulture),
        DateTime dateTime => dateTime.ToString(Format, CultureInfo.InvariantCulture),
        DateTimeOffset offset => offset.ToString(Format, CultureInfo.InvariantCulture),
        _ => null,
    };
}
