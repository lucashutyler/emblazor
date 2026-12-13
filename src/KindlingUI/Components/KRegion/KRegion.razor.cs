namespace KindlingUI;

/// <summary>
/// A part of the page that a <see cref="KPagination"/> with a <see cref="KPagination.Target"/> can update on its own:
/// with JavaScript, a page link fetches just this region for the new page instead of loading the whole page. It
/// renders a plain <c>&lt;div&gt;</c> around its content and has no look of its own.
/// </summary>
public sealed partial class KRegion
{
    private string? _registeredId;

    /// <summary>Identifies the region on the page, for <see cref="KPagination.Target"/>. Unique on the page.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = default!;

    [Parameter] public RenderFragment? ChildContent { get; set; }

    internal string Id => FormNameFor("kregion", Name);

    protected override void OnParametersSet()
    {
        if (_registeredId == Id)
        {
            return;
        }

        if (_registeredId is not null)
        {
            Kindling.UnregisterForm(_registeredId);
        }

        Kindling.Claim(Id, nameof(KRegion), $"Two KRegion components on this page are named '{Name}'. Give each a unique Name.");
        _registeredId = Id;
    }

    public void Dispose()
    {
        if (_registeredId is not null)
        {
            Kindling.UnregisterForm(_registeredId);
        }
    }
}
