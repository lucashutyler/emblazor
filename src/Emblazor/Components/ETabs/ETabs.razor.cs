using Microsoft.AspNetCore.WebUtilities;

namespace Emblazor;

/// <summary>
/// Tabs that work as links first: each tab points at <c>?tab=name</c> and the server shows that panel. With
/// JavaScript, switching happens in the browser and the URL is updated in place.
/// </summary>
public partial class ETabs
{
    private readonly List<ETab> _tabs = [];
    private string _key = "";
    private string? _registeredKey;
    private ETab? _selected;
    private ETab? _defaultTab;

    /// <summary>The <see cref="ETab"/> children.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Identifies the tabs on the page and prefixes the URL key (<c>?name.tab=</c>). Required when a page has more than one ETabs.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>Names the tab list for assistive technology, when nothing on the page labels it already.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Classes added to the theme's for this instance.</summary>
    [Parameter] public TabsClasses? Classes { get; set; }

    private string QueryKey => Name is null ? "tab" : Name + ".tab";

    internal void AddTab(ETab tab) => _tabs.Add(tab);

    internal void RemoveTab(ETab tab) => _tabs.Remove(tab);

    protected override void OnParametersSet()
    {
        _key = FormNameFor("etabs", Name);
        if (_registeredKey == _key)
        {
            return;
        }

        if (_registeredKey is not null)
        {
            PageRequest.UnregisterForm(_registeredKey);
        }

        PageRequest.RegisterForm(_key, "ETabs", Name is not null);
        _registeredKey = _key;
    }

    private Task ResolveSelection()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tab in _tabs)
        {
            if (!IsValidTabName(tab.Name))
            {
                throw new ArgumentException($"'{tab.Name}' isn't a valid ETab Name. Use letters, digits, '-' and '_'.", nameof(ETab.Name));
            }

            if (!names.Add(tab.Name))
            {
                throw new InvalidOperationException($"Two tabs in one ETabs are named '{tab.Name}'. Give each ETab a unique Name.");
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

    private string HrefFor(ETab tab) => Navigation.GetUriWithQueryParameter(QueryKey, tab == _defaultTab ? null : tab.Name);

    private string TabId(ETab tab) => $"{_key}-tab-{tab.Name}";

    private string PanelId(ETab tab) => $"{_key}-panel-{tab.Name}";

    private static bool IsValidTabName(string name) =>
        name.Length is > 0 and <= 64 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public void Dispose()
    {
        if (_registeredKey is not null)
        {
            PageRequest.UnregisterForm(_registeredKey);
        }
    }
}
