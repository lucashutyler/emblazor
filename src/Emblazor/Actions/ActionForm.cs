using Emblazor.Forms;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Emblazor.Actions;

/// <summary>
/// The hidden form every server action goes through. The client runtime submits it with fetch; without
/// JavaScript, buttons point at it through their <c>form</c> attribute and it posts like any other form.
/// Blazor's named form handling routes the POST back here, so the page is the endpoint.
/// Forms can't nest, so inside an <see cref="EForm"/> this one is rendered after it: see <see cref="ActionFormOutlet"/>.
/// </summary>
internal sealed class ActionForm : ComponentBase, IDisposable
{
    private string? _registeredName;
    private ActionFormOutlet? _outlet;

    [Parameter, EditorRequired] public string FormName { get; set; } = "";

    [Parameter, EditorRequired] public EventCallback<EmblazorAction> OnAction { get; set; }

    /// <summary>The owning component's type name, for error messages.</summary>
    [Parameter, EditorRequired] public string Owner { get; set; } = "";

    [Parameter] public bool HasExplicitName { get; set; }

    /// <summary>After a successful plain (no-JavaScript) post, redirect back so a refresh doesn't repeat the action.</summary>
    [Parameter] public bool RefreshAfterPlainPost { get; set; }

    /// <summary>Renders the form here even inside an <see cref="EForm"/>, for one that a template element holds.</summary>
    [Parameter] public bool InPlace { get; set; }

    [Parameter] public bool HasHandlers { get; set; } = true;

    [CascadingParameter] private EFormContext? EnclosingForm { get; set; }

    [CascadingParameter] private UnreachableContent? UnreachableFrom { get; set; }

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    [Inject] private EmblazorRequest Request { get; set; } = default!;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private ILogger<ActionForm> Logger { get; set; } = default!;

    [Inject] private IHostEnvironment Environment { get; set; } = default!;

    [Inject] private IOptions<EmblazorOptions> Options { get; set; } = default!;

    public static string IdFor(string formName) => formName + "-form";

    protected override void OnInitialized() => _outlet = InPlace ? null : EnclosingForm?.ActionForms;

    protected override void OnParametersSet()
    {
        // Before the name is claimed: rows of unnamed buttons would otherwise ask for names, which can't help.
        if (UnreachableFrom is not null && HasHandlers)
        {
            throw UnreachableFrom.Refuse(Owner);
        }

        _outlet?.Set(this, RenderForm);
        if (_registeredName == FormName)
        {
            return;
        }

        if (_registeredName is not null)
        {
            Request.UnregisterForm(_registeredName);
        }

        Request.RegisterForm(FormName, Owner, HasExplicitName);
        _registeredName = FormName;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (_outlet is null)
        {
            RenderForm(builder);
        }
    }

    private void RenderForm(RenderTreeBuilder builder)
    {
        // A <form> tag ends an open paragraph, except inside an <object>, which without data is only its content. A
        // form already held in a template needs no help.
        if (!InPlace)
        {
            builder.OpenElement(0, "object");
            builder.AddAttribute(1, "hidden", true);
        }

        builder.OpenElement(2, "form");
        builder.AddAttribute(3, "method", "post");
        builder.AddAttribute(4, "id", IdFor(FormName));
        builder.AddAttribute(5, "data-e-form", FormName);
        builder.AddAttribute(6, "hidden", true);
        builder.AddAttribute(7, "onsubmit", EventCallback.Factory.Create(this, SubmitAsync));
        builder.AddNamedEvent("onsubmit", FormName);
        builder.OpenComponent<AntiforgeryToken>(8);
        builder.CloseComponent();
        builder.CloseElement();
        if (!InPlace)
        {
            builder.CloseElement();
        }
    }

    private async Task SubmitAsync()
    {
        var http = HttpContext ?? throw new InvalidOperationException("Emblazor actions run only during static server-side rendering.");

        if (!ActionErrors.AntiforgeryPassed(http))
        {
            if (!Request.IsAction)
            {
                throw new InvalidOperationException(ActionErrors.AntiforgeryMissing);
            }

            Request.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, Request.Strings.AntiforgeryFailed, ActionCodes.Antiforgery));
            return;
        }

        Request.ReachedHandler = true;
        var action = new EmblazorAction(await http.Request.ReadFormAsync(), Request.IsAction);
        try
        {
            await OnAction.InvokeAsync(action);
        }
        catch (Exception ex) when (Request.IsAction && ex is not NavigationException)
        {
            Request.SetResult(ActionErrors.FromException(ex, Logger, Environment, Request.Strings, FormName));
            return;
        }

        if (Request.IsAction)
        {
            if (Request.Result is null)
            {
                Request.SetResult(ActionResponse.Success());
            }

            return;
        }

        var alreadyRedirecting = http.Response.StatusCode is >= 300 and < 400;
        if (RefreshAfterPlainPost && !alreadyRedirecting && !Request.AwaitingConfirmation && Request.Result is not { Ok: false })
        {
            Navigation.Refresh();
        }
    }

    public void Dispose()
    {
        _outlet?.Remove(this);
        if (_registeredName is not null)
        {
            Request.UnregisterForm(_registeredName);
        }
    }
}
