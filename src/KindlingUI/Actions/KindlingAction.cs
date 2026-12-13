using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Primitives;

namespace KindlingUI.Actions;

/// <summary>
/// One submitted action, as a component's handler sees it. Field names the client runtime posts are
/// prefixed with <c>k.</c> so they never collide with a consumer's own form fields.
/// </summary>
internal sealed class KindlingAction(IFormCollection form, bool isAction)
{
    public const string TypeField = "k.action";
    public const string KeyField = "k.key";
    public const string ValuePrefix = "v.";

    public IFormCollection Form { get; } = form;

    /// <summary>True for a fetch POST from the client runtime; false for a plain form submit without JavaScript.</summary>
    public bool IsAction { get; } = isAction;

    public string? Type => Single(TypeField);

    public string? Key => Single(KeyField);

    public string? Single(string field)
    {
        var values = Form[field];
        return values.Count == 1 ? values[0] : null;
    }

    public StringValues All(string field) => Form[field];

    public bool TryGetValue(string field, [NotNullWhen(true)] out string? value)
    {
        value = Single(ValuePrefix + field);
        return value is not null;
    }

    public IEnumerable<string> PostedValueFields =>
        Form.Keys.Where(k => k.StartsWith(ValuePrefix, StringComparison.Ordinal)).Select(k => k[ValuePrefix.Length..]);
}
