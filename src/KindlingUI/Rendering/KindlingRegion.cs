using KindlingUI.Actions;

namespace KindlingUI.Rendering;

/// <summary>
/// Wraps server-rendered HTML a response returns: the single region of an action response, or with an
/// <see cref="Id"/>, one of the components a region query asked for.
/// </summary>
internal sealed class KindlingRegion : ComponentBase
{
    [Parameter] public string? Id { get; set; }

    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, Id is null ? RegionMarkers.Start : RegionMarkers.StartOf(Id));
        builder.AddContent(1, ChildContent);
        builder.AddMarkupContent(2, Id is null ? RegionMarkers.End : RegionMarkers.EndOf(Id));
    }
}
