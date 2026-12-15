using KindlingUI.Actions;
using KindlingUI.Forms;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KindlingUI;

/// <summary>
/// A form whose fields bind and validate on the server. With JavaScript it submits in the background and
/// shows field errors in place; without, it posts normally and the page renders the errors.
/// </summary>
/// <remarks>
/// Not generic, like Blazor's EditForm: Razor can't infer a component's type parameter through a method-group
/// event handler, so a generic form would force <c>TModel="..."</c> onto every page.
/// </remarks>
public partial class KForm
{
    private KFormContext? _context;
    private object? _boundModel;
    private IDisposable? _validation;
    private string? _registeredName;

    /// <summary>The object the fields edit. On submit, posted values are bound onto it before validation.</summary>
    [Parameter, EditorRequired] public object Model { get; set; } = default!;

    /// <summary>Identifies the form on the page. Required when the page has more than one KForm.</summary>
    [Parameter] public string? Name { get; set; }

    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Runs on the server after the posted values bind and validate. Add errors to the submission to reject it.</summary>
    [Parameter] public EventCallback<FormSubmission> OnValidSubmit { get; set; }

    /// <summary>Clears the fields after a successful background submit, e.g. for "add another" forms.</summary>
    [Parameter] public bool ResetOnSuccess { get; set; }

    [Parameter] public FormClasses? Classes { get; set; }

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    [Inject] private IServiceProvider Services { get; set; } = default!;

    [Inject] private ILogger<KForm> Logger { get; set; } = default!;

    [Inject] private IHostEnvironment Environment { get; set; } = default!;

    private KFormContext Context => _context ?? throw new InvalidOperationException("KForm hasn't been initialized.");

    private string FormName => FormNameFor("kform", Name);

    private string FormId => ActionForm.IdFor(FormName);

    private string? State => !Context.Submitted ? null : Context.HasErrors ? "invalid" : "submitted";

    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Model);

        if (_registeredName != FormName)
        {
            if (_registeredName is not null)
            {
                Kindling.UnregisterForm(_registeredName);
            }

            Kindling.RegisterForm(FormName, "KForm", Name is not null);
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
            _context = new KFormContext(editContext, Strings);
        }
        else
        {
            _context.Reset(editContext);
        }
    }

    private async Task SubmitAsync()
    {
        var http = HttpContext ?? throw new InvalidOperationException("KForm submits only during static server-side rendering.");
        if (!ActionErrors.AntiforgeryPassed(http))
        {
            if (!Kindling.IsAction)
            {
                throw new InvalidOperationException(ActionErrors.AntiforgeryMissing);
            }

            Kindling.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, ActionErrors.AntiforgeryFailed, ActionCodes.Antiforgery));
            return;
        }

        Kindling.ReachedHandler = true;
        Context.Bind(await http.Request.ReadFormAsync(http.RequestAborted));
        try
        {
            if (await Context.ValidateAsync(http.RequestAborted) && OnValidSubmit.HasDelegate)
            {
                await OnValidSubmit.InvokeAsync(new FormSubmission(Model, Context));
            }
        }
        catch (Exception ex) when (Kindling.IsAction && ex is not NavigationException)
        {
            Kindling.SetResult(ActionErrors.FromException(ex, Logger, Environment, Strings, FormName));
            return;
        }

        if (Kindling.IsAction)
        {
            Kindling.SetResult(Context.HasErrors ? ActionResponse.Invalid(Context.ErrorsByName()) : ActionResponse.Success());
        }
    }

    public void Dispose()
    {
        _validation?.Dispose();
        if (_registeredName is not null)
        {
            Kindling.UnregisterForm(_registeredName);
        }
    }
}
