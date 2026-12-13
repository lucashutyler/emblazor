using Microsoft.AspNetCore.WebUtilities;

namespace KindlingUI;

/// <summary>
/// Tabs that work as links first: each tab points at <c>?tab=name</c> and the server shows that panel. With
/// JavaScript, switching happens in the browser and the URL is updated in place.
/// </summary>
public partial class KTabs
{
    private readonly List<KTab> _tabs = [];
    private string _key = "";
    private string? _registeredKey;
    private KTab? _selected;
    private KTab? _defaultTab;

    /// <summary>The <see cref="KTab"/> children.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Identifies the tabs on the page and prefixes the URL key (<c>?name.tab=</c>). Required when a page has more than one KTabs.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>Names the tab list for assistive technology, when nothing on the page labels it already.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    [Parameter] public TabsClasses? Classes { get; set; }

    private string QueryKey => Name is null ? "tab" : Name + ".tab";

    internal void AddTab(KTab tab) => _tabs.Add(tab);

    internal void RemoveTab(KTab tab) => _tabs.Remove(tab);

    protected override void OnParametersSet()
    {
        _key = FormNameFor("ktabs", Name);
        if (_registeredKey == _key)
        {
            return;
        }

        if (_registeredKey is not null)
        {
            Kindling.UnregisterForm(_registeredKey);
        }

        Kindling.RegisterForm(_key, "KTabs", Name is not null);
        _registeredKey = _key;
    }

    private Task ResolveSelection()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tab in _tabs)
        {
            if (!IsValidTabName(tab.Name))
            {
                throw new ArgumentException($"'{tab.Name}' isn't a valid KTab Name. Use letters, digits, '-' and '_'.", nameof(KTab.Name));
            }

            if (!names.Add(tab.Name))
            {
                throw new InvalidOperationException($"Two tabs in one KTabs are named '{tab.Name}'. Give each KTab a unique Name.");
            }
        }

        _defaultTab = _tabs.FirstOrDefault(t => !t.Disabled);
        var requested = RequestedTabName();
        _selected = _tabs.FirstOrDefault(t => !t.Disabled && t.Name == requested) ?? _defaultTab;
        return Task.CompletedTask;
    }

    private string? RequestedTabName()
    {
        var uri = Navigation.Uri;
        var queryStart = uri.IndexOf('?');
        if (queryStart < 0)
        {
            return null;
        }

        var query = QueryHelpers.ParseQuery(uri[queryStart..]);
        return query.TryGetValue(QueryKey, out var value) ? value.ToString() : null;
    }

    private string HrefFor(KTab tab) => Navigation.GetUriWithQueryParameter(QueryKey, tab == _defaultTab ? null : tab.Name);

    private string TabId(KTab tab) => $"{_key}-tab-{tab.Name}";

    private string PanelId(KTab tab) => $"{_key}-panel-{tab.Name}";

    private static bool IsValidTabName(string name) =>
        name.Length is > 0 and <= 64 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public void Dispose()
    {
        if (_registeredKey is not null)
        {
            Kindling.UnregisterForm(_registeredKey);
        }
    }
}
