namespace Emblazor.Rendering;

/// <summary>
/// Renders its content after earlier siblings and the children inside them have initialized, and runs
/// <see cref="Load"/> first. Data components put their child columns before it, so the columns have registered
/// by the time data loads. Static SSR waits for the load to finish (or streams the loading state first, with
/// StreamRendering).
/// </summary>
internal sealed class Deferred : ComponentBase
{
    // A renderer works through its queue in order, and a child inside a wrapper such as AuthorizeView joins it
    // only when the wrapper renders. Each nested Deferred queues behind one more level of wrappers.
    private const int WrapperDepth = 8;

    [Parameter, EditorRequired] public Func<Task> Load { get; set; } = default!;

    [Parameter, EditorRequired] public RenderFragment Content { get; set; } = default!;

    [Parameter] public int Remaining { get; set; } = WrapperDepth;

    protected override Task OnInitializedAsync() => Remaining == 0 ? Load() : Task.CompletedTask;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Remaining == 0)
        {
            builder.AddContent(0, Content);
            return;
        }

        builder.OpenComponent<Deferred>(1);
        builder.AddComponentParameter(2, nameof(Load), Load);
        builder.AddComponentParameter(3, nameof(Content), Content);
        builder.AddComponentParameter(4, nameof(Remaining), Remaining - 1);
        builder.CloseComponent();
    }
}
