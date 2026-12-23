using System.Globalization;
using System.Text.RegularExpressions;
using Emblazor.Rendering;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;

namespace Emblazor.Actions;

/// <summary>
/// Per-request Emblazor state. Scoped, so it lives exactly as long as one HTTP request and nothing
/// survives into the next one.
/// </summary>
internal sealed partial class EmblazorRequest(IOptions<EmblazorOptions> options, IHttpContextAccessor http)
{
    private EmblazorStrings? _strings;
    private readonly Dictionary<string, string> _formOwners = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IdScope> _idScopes = new(StringComparer.Ordinal);
    private int _nextId;

    /// <summary>True when the client runtime posted this request and expects a JSON action result.</summary>
    public bool IsAction { get; set; }

    /// <summary>
    /// The <c>data-e-id</c>s of the components whose rendering the client runtime asked for with a GET of the page,
    /// such as a paged grid after a new sort. The page renders as usual; only those components' roots are returned.
    /// </summary>
    public IReadOnlySet<string> RegionQueries { get; set; } = new HashSet<string>();

    public bool IsRegionQuery => RegionQueries.Count > 0;

    public bool AssetsRendered { get; set; }

    public HashSet<string> LinkedStylesheets { get; } = new(StringComparer.Ordinal);

    public ActionResponse? Result { get; private set; }

    /// <summary>True when a plain post's action was held to be confirmed, so the page has to show the question.</summary>
    public bool AwaitingConfirmation { get; set; }

    /// <summary>True once the POST reached the action form it was meant for and passed antiforgery validation.</summary>
    public bool ReachedHandler { get; set; }

    /// <summary>The built-in text in this request's language.</summary>
    public EmblazorStrings Strings => _strings ??= ResolveStrings();

    public void SetResult(ActionResponse result) => Result = result;

    // The middleware asks after request localization has finished, where the current culture is the server's again,
    // so the request's own culture comes from the feature localization leaves behind.
    private EmblazorStrings ResolveStrings()
    {
        if (options.Value.StringsFor is not { } stringsFor)
        {
            return options.Value.Strings;
        }

        var current = CultureInfo.CurrentUICulture;
        var culture = http.HttpContext?.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture ?? current;
        CultureInfo.CurrentUICulture = culture;
        try
        {
            return stringsFor(culture);
        }
        finally
        {
            CultureInfo.CurrentUICulture = current;
        }
    }

    public string NextId(string prefix) => $"{prefix}-{++_nextId}";

    public IdScope Ids(string scope)
    {
        if (!_idScopes.TryGetValue(scope, out var ids))
        {
            _idScopes[scope] = ids = new IdScope(scope);
        }

        return ids;
    }

    /// <summary>
    /// Claims a form name for the current page. Names must be unique and stable across requests, so a
    /// collision is a consumer error that has to be fixed by setting <c>Name</c>, never resolved by guessing.
    /// </summary>
    public void RegisterForm(string formName, string componentType, bool hasExplicitName) =>
        Claim(formName, componentType, hasExplicitName
            ? $"Two Emblazor components on this page use the form name '{formName}'. Give each {componentType} a unique Name."
            : $"There's more than one {componentType} on this page without a Name. Set a unique Name on each {componentType} so its requests and URL state can find it again.");

    /// <summary>Claims an id that must be unique on the page, failing with <paramref name="duplicateMessage"/> when it's taken.</summary>
    public void Claim(string id, string componentType, string duplicateMessage)
    {
        if (!_formOwners.TryAdd(id, componentType))
        {
            throw new InvalidOperationException(duplicateMessage);
        }
    }

    public bool HasForm(string formName) => _formOwners.ContainsKey(formName);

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
