using KindlingUI.Binding;
using Microsoft.Extensions.Primitives;

namespace KindlingUI;

/// <summary>
/// The choices a <see cref="KSelect{TValue}"/> or <see cref="KRadioGroup{TValue}"/> offers: its
/// <see cref="KOption{TValue}"/> children or, without children, every value of the enum it binds.
/// </summary>
internal sealed class FieldOptions<TValue>
{
    private static readonly Type? EnumType = (Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue)) is { IsEnum: true } type ? type : null;

    private readonly List<IOption> _children = [];

    /// <summary>The enum's values and display texts; empty when the field doesn't bind an enum.</summary>
    public static IEnumerable<(string Value, string Text)> EnumValues => EnumType is null ? [] : EnumText.Options(EnumType);

    public void Add(IOption option) => _children.Add(option);

    public void Remove(IOption option) => _children.Remove(option);

    /// <summary>
    /// Posted values are untrusted: a value binds only if the field offered it and didn't disable it. An empty
    /// post (no choice) is left to conversion, which allows it for nullable types only.
    /// </summary>
    public bool Accepts(StringValues posted, bool fromChildren)
    {
        var value = posted.Count > 0 ? posted[0] : null;
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }

        return fromChildren
            ? _children.Exists(option => !option.Disabled && option.InputValue == value)
            : EnumValues.Any(option => option.Value == value);
    }
}
