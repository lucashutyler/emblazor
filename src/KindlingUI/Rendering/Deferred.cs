namespace KindlingUI.Rendering;

/// <summary>
/// Renders its content after earlier siblings have initialized, and runs <see cref="Load"/> first. Data
/// components put their child columns before it, so the columns have registered by the time data loads.
/// Static SSR waits for the load to finish (or streams the loading state first, with StreamRendering).
/// </summary>
internal sealed class Deferred : ComponentBase
{
    [Parameter, EditorRequired] public Func<Task> Load { get; set; } = default!;

    [Parameter, EditorRequired] public RenderFragment Content { get; set; } = default!;

    protected override Task OnInitializedAsync() => Load();

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content);
}
