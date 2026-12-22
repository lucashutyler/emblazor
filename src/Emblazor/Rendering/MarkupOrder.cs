using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components.RenderTree;

namespace Emblazor.Rendering;

/// <summary>
/// The components inside another one, in the order the markup has them. Registration order can't tell this: a child
/// inside a wrapper registers after every sibling of the wrapper. Blazor has no public way to walk the tree, so this
/// reads the renderer's, see docs/decisions/0021-children-in-markup-order.md.
/// </summary>
internal static class MarkupOrder
{
    /// <summary>Puts <paramref name="registered"/> components of <paramref name="parent"/> into markup order.</summary>
    public static void Sort<T>(ComponentBase parent, List<T> registered)
        where T : class, IComponent
    {
        if (registered.Count < 2)
        {
            return;
        }

        ref var handle = ref RenderHandleOf(parent);
        var positions = new Dictionary<IComponent, int>(ReferenceEqualityComparer.Instance);
        Visit(RendererOf(ref handle), ComponentIdOf(ref handle), positions);

        var ordered = registered.OrderBy(component => positions.GetValueOrDefault(component, int.MaxValue)).ToArray();
        registered.Clear();
        registered.AddRange(ordered);
    }

#pragma warning disable BL0006 // Render tree types are read, never built.
    private static void Visit(Renderer renderer, int componentId, Dictionary<IComponent, int> positions)
    {
        var frames = FramesOf(renderer, componentId);
        for (var i = 0; i < frames.Count; i++)
        {
            var frame = frames.Array[i];
            if (frame.FrameType == RenderTreeFrameType.Component)
            {
                positions.TryAdd(frame.Component, positions.Count);
                Visit(renderer, frame.ComponentId, positions);
            }
        }
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "GetCurrentRenderTreeFrames")]
    private static extern ArrayRange<RenderTreeFrame> FramesOf(Renderer renderer, int componentId);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_renderHandle")]
    private static extern ref RenderHandle RenderHandleOf(ComponentBase component);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_renderer")]
    private static extern ref Renderer RendererOf(ref RenderHandle handle);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_componentId")]
    private static extern ref int ComponentIdOf(ref RenderHandle handle);
#pragma warning restore BL0006
}
