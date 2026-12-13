using KindlingUI.Binding;
using Microsoft.Extensions.Primitives;

namespace KindlingUI;

/// <summary>
/// What <see cref="KCheckbox{TValue}"/> and <see cref="KSwitch"/> share. An unchecked checkbox posts nothing, so
/// each renders a hidden <c>false</c> after the checkbox under the same name: a checked box posts
/// <c>true, false</c>, an unchecked one just <c>false</c>, and the field is checked when any posted value is true.
/// </summary>
internal static class CheckboxInput
{
    public static bool TryParse(StringValues posted, out bool isChecked)
    {
        isChecked = false;
        foreach (var value in posted)
        {
            if (!ValueConverter.TryConvert<bool>(value, out var on))
            {
                return false;
            }

            isChecked |= on;
        }

        return true;
    }

    /// <summary>
    /// The consumer's attributes, without <c>class</c> (it goes to the input's slot) and with <c>required</c> only
    /// when the field must be checked. Constraints from DataAnnotations don't apply: [Required] on a bool only means
    /// it has a value, which a checkbox always has.
    /// </summary>
    public static Dictionary<string, object> Attributes(IReadOnlyDictionary<string, object>? additional, bool mustBeChecked)
    {
        var attributes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (mustBeChecked)
        {
            attributes["required"] = true;
        }

        if (additional is null)
        {
            return attributes;
        }

        foreach (var (name, value) in additional)
        {
            if (!string.Equals(name, "class", StringComparison.OrdinalIgnoreCase))
            {
                attributes[name] = value;
            }
        }

        return attributes;
    }
}
