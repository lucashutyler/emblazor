using KindlingUI.Actions;
using KindlingUI.Rendering;
using KindlingUI.Theming;
using Microsoft.Extensions.Options;

namespace KindlingUI;

/// <summary>Shared plumbing for every KindlingUI component: theme resolution, slot classes and ids.</summary>
public abstract class KindlingComponentBase : ComponentBase
{
    /// <summary>Extra classes for the component's root element, added to the theme's.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Any other attributes, applied to the component's root element.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    [CascadingParameter] private KindlingTheme? CascadingTheme { get; set; }

    [Inject] private IOptions<KindlingOptions> OptionsAccessor { get; set; } = default!;

    [Inject] private KindlingRequest RequestState { get; set; } = default!;

    protected KindlingTheme Theme => CascadingTheme ?? OptionsAccessor.Value.Theme;

    protected KindlingStrings Strings => OptionsAccessor.Value.Strings;

    /// <summary>True while serving an action request, when only the action form and any requested region matter.</summary>
    protected bool IsActionRequest => RequestState.IsAction;

    private protected bool IsStaticPreview => OptionsAccessor.Value.StaticPreview;

    private protected KindlingRequest Kindling => RequestState;

    /// <summary>Classes for the root element: theme slot, instance slot, then <see cref="Class"/>.</summary>
    protected string? RootClass(string? themeSlot, string? instanceSlot) =>
        Css.Join(themeSlot, instanceSlot, Class, AdditionalAttributes?.GetValueOrDefault("class") as string);

    /// <summary>Classes for a non-root slot. Instance classes are added to the theme's, never replacing them.</summary>
    protected static string? Slot(string? themeSlot, string? instanceSlot) => Css.Join(themeSlot, instanceSlot);

    protected static string? Slot(string? themeSlot, string? instanceSlot, string? variantTheme, string? variantInstance) =>
        Css.Join(themeSlot, instanceSlot, variantTheme, variantInstance);

    /// <summary>A page-unique id for ARIA relationships. Only needs to be unique within one response.</summary>
    protected string NewId(string prefix = "k") => RequestState.NextId(prefix);

    private protected static string FormNameFor(string prefix, string? name) => KindlingRequest.FormNameFor(prefix, name);

    /// <summary>Links styles and the runtime the first time any component renders on a page.</summary>
    private protected static RenderFragment KindlingAssetsFragment { get; } = builder =>
    {
        builder.OpenComponent<KindlingAssets>(0);
        builder.CloseComponent();
    };

    /// <summary>The hidden form this component's server actions post through.</summary>
    private protected RenderFragment ActionFormFragment(string formName, Func<KindlingAction, Task> onAction, string owner, bool hasExplicitName, bool refreshAfterPlainPost = false) => builder =>
    {
        builder.OpenComponent<ActionForm>(0);
        builder.AddComponentParameter(1, nameof(ActionForm.FormName), formName);
        builder.AddComponentParameter(2, nameof(ActionForm.OnAction), EventCallback.Factory.Create(this, onAction));
        builder.AddComponentParameter(3, nameof(ActionForm.Owner), owner);
        builder.AddComponentParameter(4, nameof(ActionForm.HasExplicitName), hasExplicitName);
        builder.AddComponentParameter(5, nameof(ActionForm.RefreshAfterPlainPost), refreshAfterPlainPost);
        builder.CloseComponent();
    };

    /// <summary>Runs <paramref name="load"/>, then renders <paramref name="content"/>, after earlier siblings initialized.</summary>
    private protected static RenderFragment DeferredFragment(Func<Task> load, RenderFragment content) => builder =>
    {
        builder.OpenComponent<Deferred>(0);
        builder.AddComponentParameter(1, nameof(Deferred.Load), load);
        builder.AddComponentParameter(2, nameof(Deferred.Content), content);
        builder.CloseComponent();
    };

    /// <summary>
    /// Renders a component's root, wrapped as the response's region when this request is the client asking for that
    /// component's rendering at the new URL (see <see cref="KindlingRequest.RegionQueries"/>).
    /// </summary>
    private protected RenderFragment RootOrRegion(string id, RenderFragment root) => !Kindling.RegionQueries.Contains(id) ? root : builder =>
    {
        builder.OpenComponent<KindlingRegion>(0);
        builder.AddComponentParameter(1, nameof(KindlingRegion.Id), id);
        builder.AddComponentParameter(2, nameof(KindlingRegion.ChildContent), root);
        builder.CloseComponent();
    };

    /// <summary>Wraps the one region an action response returns as server-rendered HTML.</summary>
    private protected static RenderFragment RegionFragment(RenderFragment content) => builder =>
    {
        builder.OpenComponent<KindlingRegion>(0);
        builder.AddComponentParameter(1, nameof(KindlingRegion.ChildContent), content);
        builder.CloseComponent();
    };
}
