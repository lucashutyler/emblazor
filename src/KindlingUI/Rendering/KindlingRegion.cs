using KindlingUI.Actions;

namespace KindlingUI.Rendering;

/// <summary>Wraps the single region an action response returns as server-rendered HTML.</summary>
internal sealed class KindlingRegion : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddMarkupContent(0, RegionMarkers.Start);
        builder.AddContent(1, ChildContent);
        builder.AddMarkupContent(2, RegionMarkers.End);
    }
}
