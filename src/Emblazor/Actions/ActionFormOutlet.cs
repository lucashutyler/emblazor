namespace Emblazor.Actions;

/// <summary>
/// Collects the action forms of the components inside an <see cref="EForm"/>, which renders them after its own. Nested,
/// the browser would drop their form tags and post their hidden fields with the outer form.
/// </summary>
internal sealed class ActionFormOutlet
{
    private readonly Dictionary<ActionForm, RenderFragment> _forms = [];
    private Action? _changed;

    public void Set(ActionForm form, RenderFragment content)
    {
        if (_forms.TryAdd(form, content))
        {
            _changed?.Invoke();
        }
    }

    public void Remove(ActionForm form)
    {
        if (_forms.Remove(form))
        {
            _changed?.Invoke();
        }
    }

    /// <summary>Where the forms are rendered.</summary>
    internal sealed class Target : ComponentBase, IDisposable
    {
        [Parameter, EditorRequired] public ActionFormOutlet Outlet { get; set; } = default!;

        protected override void OnInitialized() => Outlet._changed = StateHasChanged;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            foreach (var (form, content) in Outlet._forms)
            {
                builder.OpenRegion(0);
                builder.AddContent(1, content);
                builder.CloseRegion();
            }
        }

        public void Dispose() => Outlet._changed = null;
    }
}
