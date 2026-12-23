namespace Emblazor;

/// <summary>One step of the enclosing <see cref="EStepper"/>. Steps render nothing themselves; the stepper shows the current one.</summary>
public sealed class EStep : ComponentBase, IDisposable
{
    [CascadingParameter] private EStepper? Stepper { get; set; }

    /// <summary>The step's name in the indicator.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>A short line under the title in the indicator.</summary>
    [Parameter] public string? Description { get; set; }

    /// <summary>The step's value in the URL, e.g. <c>account</c>. Defaults to its position, starting at 1.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>The step's content, shown while it's the current step.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The Name of an <c>EForm</c> in this step. Next (or Finish, on the last step) then submits that form, and its
    /// <c>OnValidSubmit</c> moves on, usually by navigating to the next step. With <see cref="EStepper.Data"/>, the
    /// stepper does that itself.
    /// </summary>
    [Parameter] public string? Form { get; set; }

    protected override void OnInitialized()
    {
        if (Stepper is null)
        {
            throw new InvalidOperationException("EStep must be placed inside an EStepper.");
        }

        Stepper.AddStep(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Stepper?.RemoveStep(this);
}
