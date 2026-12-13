using System.Text.RegularExpressions;

namespace KindlingUI.Actions;

/// <summary>
/// Per-request KindlingUI state. Scoped, so it lives exactly as long as one HTTP request and nothing
/// survives into the next one.
/// </summary>
internal sealed partial class KindlingRequest
{
    private readonly Dictionary<string, string> _formOwners = new(StringComparer.Ordinal);
    private int _nextId;

    /// <summary>True when the client runtime posted this request and expects a JSON action result.</summary>
    public bool IsAction { get; set; }

    /// <summary>
    /// The <c>data-k-id</c> of the component whose rendering the client runtime asked for with a GET of the page,
    /// such as a paged grid after a new sort. The page renders as usual; only that component's root is returned.
    /// </summary>
    public string? RegionQuery { get; set; }

    public bool AssetsRendered { get; set; }

    public ActionResponse? Result { get; private set; }

    public void SetResult(ActionResponse result) => Result = result;

    public string NextId(string prefix) => $"{prefix}-{++_nextId}";

    /// <summary>
    /// Claims a form name for the current page. Names must be unique and stable across requests, so a
    /// collision is a consumer error that has to be fixed by setting <c>Name</c>, never resolved by guessing.
    /// </summary>
    public void RegisterForm(string formName, string componentType, bool hasExplicitName)
    {
        if (_formOwners.TryAdd(formName, componentType))
        {
            return;
        }

        throw new InvalidOperationException(hasExplicitName
            ? $"Two KindlingUI components on this page use the form name '{formName}'. Give each {componentType} a unique Name."
            : $"There's more than one {componentType} on this page without a Name. Set a unique Name on each {componentType} so its requests and URL state can find it again.");
    }

    public void UnregisterForm(string formName) => _formOwners.Remove(formName);

    /// <summary>True for a string shaped like the ids <see cref="FormNameFor"/> produces.</summary>
    public static bool IsValidId(string id) => ValidId().IsMatch(id);

    public static string FormNameFor(string prefix, string? name)
    {
        if (name is null)
        {
            return prefix;
        }

        if (!ValidName().IsMatch(name))
        {
            throw new ArgumentException($"'{name}' isn't a valid component Name. Use letters, digits, '-' and '_', starting with a letter.", nameof(name));
        }

        return $"{prefix}-{name}";
    }

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_-]{0,63}$")]
    private static partial Regex ValidName();

    [GeneratedRegex("^[a-z]+(-[A-Za-z][A-Za-z0-9_-]{0,63})?$")]
    private static partial Regex ValidId();
}
