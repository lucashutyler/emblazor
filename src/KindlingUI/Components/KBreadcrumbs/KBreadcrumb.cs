namespace KindlingUI;

/// <summary>
/// One step of the enclosing <see cref="KBreadcrumbs"/>. It renders nothing itself; the trail renders it, and
/// marks the last step as the current page.
/// </summary>
public sealed class KBreadcrumb : ComponentBase, IDisposable
{
    [CascadingParameter] private KBreadcrumbs? Trail { get; set; }

    /// <summary>Where the step links to. Without it, the step is plain text.</summary>
    [Parameter] public string? Href { get; set; }

    /// <summary>The step's text. Ignored when <see cref="ChildContent"/> is set.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>The step's content, e.g. an icon and text.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override void OnInitialized()
    {
        if (Trail is null)
        {
            throw new InvalidOperationException("KBreadcrumb must be placed inside a KBreadcrumbs.");
        }

        Trail.AddCrumb(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Trail?.RemoveCrumb(this);
}
