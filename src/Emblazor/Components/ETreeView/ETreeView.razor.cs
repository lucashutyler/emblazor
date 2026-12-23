using System.Globalization;
using System.Linq.Expressions;
using Emblazor.Actions;
using Emblazor.Binding;
using Microsoft.AspNetCore.WebUtilities;

namespace Emblazor;

/// <summary>
/// A tree of nested lists. Branches are <c>details</c> elements, so they open and close without JavaScript;
/// with it, the tree gets arrow-key navigation, typeahead and selection. Nodes whose children aren't loaded
/// fetch them from the server, which renders just those children with the node template.
/// </summary>
public partial class ETreeView<TItem> : EmblazorComponentBase
{
    private const int MaxLevel = 64;
    private const int MaxOpenKeys = 32;

    private readonly Dictionary<string, IReadOnlyList<TItem>> _loaded = new(StringComparer.Ordinal);
    private MemberPath<TItem, object>? _key;
    private IReadOnlyList<TItem> _roots = [];
    private string[] _openKeys = [];
    private (IReadOnlyList<TItem> Children, int Level)? _region;

    /// <summary>Names the tree for assistive technology.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>The root nodes. Never enumerated while the tree answers a server action.</summary>
    [Parameter] public IEnumerable<TItem>? Items { get; set; }

    /// <summary>A node's children, or null when they aren't loaded yet and <see cref="HasChildren"/> says there are some.</summary>
    [Parameter] public Func<TItem, IEnumerable<TItem>?>? ChildrenOf { get; set; }

    /// <summary>Whether a node whose children aren't loaded has any. Those nodes load them through <see cref="ChildrenProvider"/>.</summary>
    [Parameter] public Func<TItem, bool>? HasChildren { get; set; }

    /// <summary>Loads a node's children on the server, by the node's key, when someone first opens it.</summary>
    [Parameter] public ETreeChildrenProvider<TItem>? ChildrenProvider { get; set; }

    /// <summary>Identifies a node, e.g. <c>n => n.Id</c>. Required for lazy loading and selection.</summary>
    [Parameter] public Expression<Func<TItem, object>>? ItemKey { get; set; }

    /// <summary>The node template. Defaults to <see cref="ItemText"/>.</summary>
    [Parameter] public RenderFragment<TItem>? ChildContent { get; set; }

    /// <summary>A node's text when there's no template. Defaults to <c>ToString()</c>.</summary>
    [Parameter] public Func<TItem, string>? ItemText { get; set; }

    /// <summary>Which nodes start open.</summary>
    [Parameter] public Func<TItem, bool>? IsExpanded { get; set; }

    /// <summary>Adds a checkbox (Multiple) or radio button (Single) to every node. Selection is reported through <see cref="OnSelectionChanged"/>.</summary>
    [Parameter] public ESelectionMode SelectionMode { get; set; }

    /// <summary>Which nodes start selected.</summary>
    [Parameter] public Func<TItem, bool>? IsSelected { get; set; }

    /// <summary>Runs with the keys of every selected node the page has loaded whenever the selection changes.</summary>
    [Parameter] public EventCallback<TreeSelection> OnSelectionChanged { get; set; }

    /// <summary>Identifies the tree on the page and prefixes its URL state. Required when a page has more than one tree with server actions.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public TreeViewClasses? Classes { get; set; }

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private string FormName => FormNameFor("etree", Name);

    private string ActionFormId => ActionForm.IdFor(FormName);

    /// <summary>The query key listing nodes opened without JavaScript, whose children the server loads up front.</summary>
    private string OpenKey => Name is null ? "open" : Name + ".open";

    private bool HasSelection => SelectionMode != ESelectionMode.None;

    private bool HasActions => ChildrenProvider is not null || (HasSelection && OnSelectionChanged.HasDelegate);

    private string? SelectionName => HasSelection ? SelectionMode.ToString().ToLowerInvariant() : null;

    private CancellationToken Aborted => HttpContext?.RequestAborted ?? CancellationToken.None;

    protected override void OnParametersSet()
    {
        if (HasChildren is not null && ChildrenProvider is null)
        {
            throw new InvalidOperationException("ETreeView needs a ChildrenProvider to load the children of nodes that HasChildren marks but ChildrenOf doesn't return.");
        }

        if (ItemKey is not null && _key is null)
        {
            _key = MemberPath<TItem, object>.Parse(ItemKey);
        }

        if (_key is null && (ChildrenProvider is not null || HasSelection))
        {
            throw new InvalidOperationException("ETreeView needs an ItemKey (e.g. ItemKey=\"n => n.Id\") for lazy loading and selection.");
        }
    }

    protected override Task OnParametersSetAsync() => IsActionRequest ? Task.CompletedTask : LoadAsync();

    private async Task LoadAsync()
    {
        _roots = Items?.ToList() ?? [];
        _openKeys = ParseOpenKeys();
        _loaded.Clear();
        if (_openKeys.Length == 0 || ChildrenProvider is null)
        {
            return;
        }

        var pending = new Queue<TItem>(_roots);
        while (pending.TryDequeue(out var item))
        {
            var key = KeyText(item)!;
            var children = ChildrenOf?.Invoke(item)?.ToList();
            if (children is null && _openKeys.Contains(key) && (HasChildren?.Invoke(item) ?? false))
            {
                children = (await ChildrenProvider(new ETreeChildrenRequest { Key = _key!.Getter(item), CancellationToken = Aborted })).ToList();
                _loaded[key] = children;
            }

            foreach (var child in children ?? [])
            {
                pending.Enqueue(child);
            }
        }
    }

    private string[] ParseOpenKeys()
    {
        var uri = Navigation.Uri;
        var queryStart = uri.IndexOf('?');
        if (queryStart < 0 || !QueryHelpers.ParseQuery(uri[queryStart..]).TryGetValue(OpenKey, out var values))
        {
            return [];
        }

        return values.OfType<string>().Where(v => v.Length > 0).Distinct(StringComparer.Ordinal).Take(MaxOpenKeys).ToArray();
    }

    private IReadOnlyList<TItem>? ChildrenFor(TItem item, string? key)
    {
        if (ChildrenOf?.Invoke(item) is { } children)
        {
            return children as IReadOnlyList<TItem> ?? children.ToList();
        }

        return key is not null && _loaded.TryGetValue(key, out var loaded) ? loaded : null;
    }

    private string OpenHref(string key) =>
        Navigation.GetUriWithQueryParameters(new Dictionary<string, object?> { [OpenKey] = _openKeys.Append(key).Distinct(StringComparer.Ordinal).ToArray() });

    private string? KeyText(TItem item) => _key is null ? null : ValueConverter.ToInputValue(_key.Getter(item)) ?? "";

    private bool TryParseKey(string? text, out object key)
    {
        key = default!;
        if (_key is null || string.IsNullOrEmpty(text) || !ValueConverter.TryConvert(text, _key.Property.PropertyType, out var converted) || converted is null)
        {
            return false;
        }

        key = converted;
        return true;
    }

    private Task HandleActionAsync(EmblazorAction action) => action.Type switch
    {
        "expand" => HandleExpandAsync(action),
        "select" => HandleSelectAsync(action),
        _ => Reject("Unknown tree action."),
    };

    private async Task HandleExpandAsync(EmblazorAction action)
    {
        if (ChildrenProvider is null)
        {
            await Reject("This tree doesn't load children.");
            return;
        }

        if (!TryParseKey(action.Key, out var key))
        {
            await Reject("The node key isn't valid.");
            return;
        }

        if (!int.TryParse(action.Single("e.level"), NumberStyles.None, CultureInfo.InvariantCulture, out var level) || level is < 1 or >= MaxLevel)
        {
            await Reject("The node level isn't valid.");
            return;
        }

        var children = await ChildrenProvider(new ETreeChildrenRequest { Key = key, CancellationToken = Aborted });
        _region = (children.ToList(), level + 1);
        PageRequest.SetResult(new ActionResponse { WantsRegion = true });
    }

    private async Task HandleSelectAsync(EmblazorAction action)
    {
        if (!HasSelection || !OnSelectionChanged.HasDelegate)
        {
            await Reject("This tree doesn't report selection.");
            return;
        }

        var posted = action.All("e.selected");
        if (SelectionMode == ESelectionMode.Single && posted.Count > 1)
        {
            await Reject("Only one node can be selected.");
            return;
        }

        var keys = new List<object>(posted.Count);
        foreach (var text in posted)
        {
            if (!TryParseKey(text, out var key))
            {
                await Reject("A selected node key isn't valid.");
                return;
            }

            keys.Add(key);
        }

        await OnSelectionChanged.InvokeAsync(new TreeSelection(keys));
    }

    private Task Reject(string message)
    {
        PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, message));
        return Task.CompletedTask;
    }
}
