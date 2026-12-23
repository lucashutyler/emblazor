using Emblazor.Actions;
using Emblazor.Rendering;
using Emblazor.Theming;
using Microsoft.Extensions.Options;

namespace Emblazor;

/// <summary>Shared plumbing for every Emblazor component: theme resolution, slot classes and ids.</summary>
public abstract class EmblazorComponentBase : ComponentBase
{
    /// <summary>Extra classes for the component's root element, added to the theme's.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// Any other attributes, applied to the component's root element. A field applies them to its control, and a nav
    /// link to its <c>&lt;a&gt;</c>.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    [CascadingParameter] private EmblazorTheme? CascadingTheme { get; set; }

    [CascadingParameter] private IdScope? Ids { get; set; }

    [Inject] private IOptions<EmblazorOptions> OptionsAccessor { get; set; } = default!;

    [Inject] private EmblazorRequest RequestState { get; set; } = default!;

    [Inject] private NavigationManager CurrentPage { get; set; } = default!;

    private ConfirmationStep? _confirmation;

    protected EmblazorTheme Theme => CascadingTheme ?? OptionsAccessor.Value.Theme;

    protected EmblazorStrings Strings => RequestState.Strings;

    /// <summary>True while serving an action request, when only the action form and any requested region matter.</summary>
    protected bool IsActionRequest => RequestState.IsAction;

    private protected bool IsStaticPreview => OptionsAccessor.Value.StaticPreview;

    private protected EmblazorRequest PageRequest => RequestState;

    /// <summary>A disabled control renders no way to send its action, but the post can be crafted.</summary>
    private protected void RefuseDisabled() =>
        PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, Strings.ControlDisabled));

    /// <summary>
    /// The runtime asks before it posts. A plain post means nothing has asked (no JavaScript, or its script didn't
    /// run), so the action is held and <see cref="Confirmation"/> renders the question. True when it was held.
    /// </summary>
    private protected bool HoldForConfirmation(EmblazorAction action, ConfirmationStep? step)
    {
        if (action.IsAction || step is null || action.Form.ContainsKey(ConfirmationStep.ConfirmedField))
        {
            return false;
        }

        _confirmation = step;
        RequestState.AwaitingConfirmation = true;
        return true;
    }

    private protected RenderFragment? Confirmation => _confirmation is not { } step ? null : builder =>
    {
        var id = step.FormId + "-confirm";
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", Css.Join(Theme.Alert.Root, Theme.Alert.Warning));
        builder.AddAttribute(2, "data-level", "warning");
        builder.AddAttribute(3, "role", "group");
        builder.AddAttribute(4, "aria-labelledby", id);
        builder.AddAttribute(5, "data-e-confirm-step");
        builder.OpenElement(10, "div");
        builder.AddAttribute(11, "class", Theme.Alert.Content);
        builder.AddAttribute(12, "id", id);
        if (step.Title is not null)
        {
            builder.OpenElement(13, "strong");
            builder.AddAttribute(14, "class", Theme.Alert.Title);
            builder.AddContent(15, step.Title);
            builder.CloseElement();
        }

        builder.OpenElement(16, "p");
        builder.AddAttribute(17, "class", Theme.Alert.Description);
        builder.AddContent(18, step.Message);
        builder.CloseElement();
        builder.CloseElement();

        foreach (var (name, value) in step.Fields)
        {
            builder.OpenElement(20, "input");
            builder.AddAttribute(21, "type", "hidden");
            builder.AddAttribute(22, "form", step.FormId);
            builder.AddAttribute(23, "name", name);
            builder.AddAttribute(24, "value", value);
            builder.CloseElement();
        }

        builder.OpenElement(30, "button");
        builder.AddAttribute(31, "type", "submit");
        builder.AddAttribute(32, "form", step.FormId);
        builder.AddAttribute(33, "name", ConfirmationStep.ConfirmedField);
        builder.AddAttribute(34, "value", "true");
        builder.AddAttribute(35, "class", NestedButtonClass(step.Danger ? ButtonVariant.Danger : ButtonVariant.Primary, ESize.Small, null, null));
        builder.AddContent(36, Strings.Confirm);
        builder.CloseElement();
        builder.OpenElement(40, "a");
        builder.AddAttribute(41, "class", NestedButtonClass(ButtonVariant.Outline, ESize.Small, null, null));
        builder.AddAttribute(42, "href", CurrentPage.Uri);
        builder.AddAttribute(43, "autofocus", true);
        builder.AddContent(44, Strings.Cancel);
        builder.CloseElement();
        builder.CloseElement();
    };

    /// <summary>An attribute the component also sets itself, so what the consumer passed has to be merged, not overwritten.</summary>
    private protected string? Passed(string attribute) => AdditionalAttributes?.GetValueOrDefault(attribute) as string;

    /// <summary>Classes for the root element: theme slot, instance slot, then <see cref="Class"/>.</summary>
    protected string? RootClass(string? themeSlot, string? instanceSlot) =>
        Css.Join(themeSlot, instanceSlot, Class, AdditionalAttributes?.GetValueOrDefault("class") as string);

    /// <summary>Classes for a non-root slot. Instance classes are added to the theme's, never replacing them.</summary>
    protected static string? Slot(string? themeSlot, string? instanceSlot) => Css.Join(themeSlot, instanceSlot);

    protected static string? Slot(string? themeSlot, string? instanceSlot, string? variantTheme, string? variantInstance) =>
        Css.Join(themeSlot, instanceSlot, variantTheme, variantInstance);

    /// <summary>A button inside another component: the theme's button look, then the component's slot, which only adds.</summary>
    private protected string? NestedButtonClass(ButtonVariant variant, ESize size, string? themeSlot, string? instanceSlot) =>
        Css.Join(Theme.Button.Root, Theme.Button.Variant(variant), Theme.Button.Size(size), themeSlot, instanceSlot);

    /// <summary>A page-unique id for ARIA relationships. Only needs to be unique within one response.</summary>
    protected string NewId(string prefix = "e") => Ids?.Next(prefix) ?? RequestState.NextId(prefix);

    private protected static string FormNameFor(string prefix, string? name) => EmblazorRequest.FormNameFor(prefix, name);

    /// <summary>Numbers the ids of the components in <paramref name="content"/> within <paramref name="scope"/>.</summary>
    private protected RenderFragment WithIds(string scope, RenderFragment content) => builder =>
    {
        builder.OpenComponent<CascadingValue<IdScope>>(0);
        builder.AddComponentParameter(1, nameof(CascadingValue<IdScope>.Value), RequestState.Ids(scope));
        builder.AddComponentParameter(2, nameof(CascadingValue<IdScope>.IsFixed), true);
        builder.AddComponentParameter(3, nameof(CascadingValue<IdScope>.ChildContent), content);
        builder.CloseComponent();
    };

    private protected static RenderFragment Unreachable(UnreachableContent kind, RenderFragment content) => builder =>
    {
        builder.OpenComponent<CascadingValue<UnreachableContent>>(0);
        builder.AddComponentParameter(1, nameof(CascadingValue<UnreachableContent>.Value), kind);
        builder.AddComponentParameter(2, nameof(CascadingValue<UnreachableContent>.IsFixed), true);
        builder.AddComponentParameter(3, nameof(CascadingValue<UnreachableContent>.ChildContent), content);
        builder.CloseComponent();
    };

    /// <summary>Links styles and the runtime the first time any component renders on a page.</summary>
    private protected static RenderFragment EmblazorAssetsFragment { get; } = builder =>
    {
        builder.OpenComponent<EmblazorAssets>(0);
        builder.CloseComponent();
    };

    /// <summary>
    /// The hidden form this component's server actions post through. <paramref name="hasHandlers"/> is false when the
    /// consumer handles none of them, so the component also works where an action couldn't reach it.
    /// </summary>
    private protected RenderFragment ActionFormFragment(string formName, Func<EmblazorAction, Task> onAction, string owner, bool hasExplicitName, bool refreshAfterPlainPost = false, bool inPlace = false, bool hasHandlers = true) => builder =>
    {
        builder.OpenComponent<ActionForm>(0);
        builder.AddComponentParameter(1, nameof(ActionForm.FormName), formName);
        builder.AddComponentParameter(2, nameof(ActionForm.OnAction), EventCallback.Factory.Create(this, onAction));
        builder.AddComponentParameter(3, nameof(ActionForm.Owner), owner);
        builder.AddComponentParameter(4, nameof(ActionForm.HasExplicitName), hasExplicitName);
        builder.AddComponentParameter(5, nameof(ActionForm.RefreshAfterPlainPost), refreshAfterPlainPost);
        builder.AddComponentParameter(6, nameof(ActionForm.InPlace), inPlace);
        builder.AddComponentParameter(7, nameof(ActionForm.HasHandlers), hasHandlers);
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
    /// component's rendering at the new URL (see <see cref="EmblazorRequest.RegionQueries"/>).
    /// </summary>
    private protected RenderFragment RootOrRegion(string id, RenderFragment root) => !PageRequest.RegionQueries.Contains(id) ? root : builder =>
    {
        builder.OpenComponent<EmblazorRegion>(0);
        builder.AddComponentParameter(1, nameof(EmblazorRegion.Id), id);
        builder.AddComponentParameter(2, nameof(EmblazorRegion.ChildContent), root);
        builder.CloseComponent();
    };

    /// <summary>Wraps the one region an action response returns as server-rendered HTML.</summary>
    private protected static RenderFragment RegionFragment(RenderFragment content) => builder =>
    {
        builder.OpenComponent<EmblazorRegion>(0);
        builder.AddComponentParameter(1, nameof(EmblazorRegion.ChildContent), content);
        builder.CloseComponent();
    };
}
