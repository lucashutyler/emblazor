namespace Emblazor;

/// <summary>
/// A part of the page that an <see cref="EPagination"/> with an <see cref="EPagination.Target"/> can update on its own:
/// with JavaScript, a page link fetches just this region for the new page instead of loading the whole page. It
/// renders a plain <c>&lt;div&gt;</c> around its content and has no look of its own.
/// </summary>
public sealed partial class ERegion
{
    private string? _registeredId;

    /// <summary>Identifies the region on the page, for <see cref="EPagination.Target"/>. Unique on the page.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = default!;

    /// <summary>The content that is updated together when the URL's state changes.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    internal string Id => FormNameFor("eregion", Name);

    protected override void OnParametersSet()
    {
        if (_registeredId == Id)
        {
            return;
        }

        if (_registeredId is not null)
        {
            PageRequest.UnregisterForm(_registeredId);
        }

        PageRequest.Claim(Id, nameof(ERegion), $"Two ERegion components on this page are named '{Name}'. Give each a unique Name.");
        _registeredId = Id;
    }

    public void Dispose()
    {
        if (_registeredId is not null)
        {
            PageRequest.UnregisterForm(_registeredId);
        }
    }
}
