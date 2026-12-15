namespace Emblazor;

/// <summary>
/// One tab of the enclosing <see cref="ETabs"/>. It renders nothing itself; the tabs render its title in the tab
/// list and its content in a panel.
/// </summary>
public sealed class ETab : ComponentBase, IDisposable
{
    [CascadingParameter] private ETabs? Tabs { get; set; }

    /// <summary>The tab's label.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>Identifies the tab in the URL, e.g. <c>?tab=billing</c>. Letters, digits, '-' and '_'.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>Shows the tab but doesn't let anyone select it.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>The panel's content.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override void OnInitialized()
    {
        if (Tabs is null)
        {
            throw new InvalidOperationException("ETab must be placed inside an ETabs.");
        }

        Tabs.AddTab(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Tabs?.RemoveTab(this);
}
