using Emblazor.Actions;
using Emblazor.Forms;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Emblazor;

/// <summary>
/// A form whose fields bind and validate on the server. With JavaScript it submits in the background and
/// shows field errors in place; without, it posts normally, and the page renders the errors or redirects back
/// to itself after a valid submit.
/// </summary>
/// <remarks>
/// Not generic, like Blazor's EditForm: Razor can't infer a component's type parameter through a method-group
/// event handler, so a generic form would force <c>TModel="..."</c> onto every page.
/// </remarks>
public partial class EForm
{
    private EFormContext? _context;
    private object? _boundModel;
    private IDisposable? _validation;
    private string? _registeredName;

    /// <summary>The object the fields edit. On submit, posted values are bound onto it before validation.</summary>
    [Parameter, EditorRequired] public object Model { get; set; } = default!;

    /// <summary>Identifies the form on the page. Required when the page has more than one EForm.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>The form's fields and buttons.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Runs on the server after the posted values bind and validate. Add errors to the submission to reject it.</summary>
    [Parameter] public EventCallback<FormSubmission> OnValidSubmit { get; set; }

    /// <summary>
    /// Clears the fields after a successful background submit, e.g. for "add another" forms. Without JavaScript,
    /// the redirect after a valid submit always shows the fields as the model then has them.
    /// </summary>
    [Parameter] public bool ResetOnSuccess { get; set; }

    /// <summary>Classes added to the theme's for this instance.</summary>
    [Parameter] public FormClasses? Classes { get; set; }

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    [CascadingParameter] private UnreachableContent? UnreachableFrom { get; set; }

    [CascadingParameter] private EStepper? Stepper { get; set; }

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private IServiceProvider Services { get; set; } = default!;

    [Inject] private ILogger<EForm> Logger { get; set; } = default!;

    [Inject] private IHostEnvironment Environment { get; set; } = default!;

    private EFormContext Context => _context ?? throw new InvalidOperationException("EForm hasn't been initialized.");

    private string FormName => FormNameFor("eform", Name);

    private string FormId => ActionForm.IdFor(FormName);

    private string? State => !Context.Submitted ? null : Context.HasErrors ? "invalid" : "submitted";

    private RenderFragment ActionFormsFragment => builder =>
    {
        builder.OpenComponent<ActionFormOutlet.Target>(0);
        builder.AddComponentParameter(1, nameof(ActionFormOutlet.Target.Outlet), Context.ActionForms);
        builder.CloseComponent();
    };

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Model);
        if (UnreachableFrom is not null)
        {
            throw UnreachableFrom.Refuse("EForm");
        }

        if (Passed("id") is { } id && Stepper?.Submits(Name) == true)
        {
            throw new InvalidOperationException(
                $"The EForm '{Name}' is submitted by its step's Next button, which finds it by an id that comes from Name. Remove id=\"{id}\".");
        }

        if (_registeredName != FormName)
        {
            if (_registeredName is not null)
            {
                PageRequest.UnregisterForm(_registeredName);
            }

            PageRequest.RegisterForm(FormName, "EForm", Name is not null);
            _registeredName = FormName;
        }

        if (ReferenceEquals(Model, _boundModel))
        {
            return;
        }

        _boundModel = Model;
        _validation?.Dispose();
        var editContext = new EditContext(Model);
        _validation = editContext.EnableDataAnnotationsValidation(Services);
        if (_context is null)
        {
            _context = new EFormContext(editContext, Strings, Services);
        }
        else
        {
            _context.Reset(editContext);
        }
    }

    private async Task SubmitAsync()
    {
        var http = HttpContext ?? throw new InvalidOperationException("EForm submits only during static server-side rendering.");
        if (!ActionErrors.AntiforgeryPassed(http))
        {
            if (!PageRequest.IsAction)
            {
                throw new InvalidOperationException(ActionErrors.AntiforgeryMissing);
            }

            PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, Strings.AntiforgeryFailed, ActionCodes.Antiforgery));
            return;
        }

        PageRequest.ReachedHandler = true;
        var form = await http.Request.ReadFormAsync(http.RequestAborted);
        try
        {
            await Context.BindAsync(form);
            if (await Context.ValidateAsync(http.RequestAborted) && OnValidSubmit.HasDelegate)
            {
                await OnValidSubmit.InvokeAsync(new FormSubmission(Model, Context));
            }

            if (!Context.HasErrors && http.Response.StatusCode is not (>= 300 and < 400) && Stepper?.Submits(Name) == true)
            {
                Stepper.Advance();
            }
        }
        catch (Exception ex) when (PageRequest.IsAction && ex is not NavigationException)
        {
            PageRequest.SetResult(ActionErrors.FromException(ex, Logger, Environment, Strings, FormName));
            return;
        }

        if (PageRequest.IsAction)
        {
            PageRequest.SetResult(Context.HasErrors ? ActionResponse.Invalid(Context.ErrorsByName()) : ActionResponse.Success());
            return;
        }

        // Post/redirect/get, so a refresh doesn't submit again and the next page's fields start from the model.
        var alreadyRedirecting = http.Response.StatusCode is >= 300 and < 400;
        if (!Context.HasErrors && !alreadyRedirecting)
        {
            Navigation.Refresh();
        }
    }

    public void Dispose()
    {
        _validation?.Dispose();
        if (_registeredName is not null)
        {
            PageRequest.UnregisterForm(_registeredName);
        }
    }
}
