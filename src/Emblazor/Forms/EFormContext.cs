using System.ComponentModel.DataAnnotations;
using Emblazor.Actions;
using Microsoft.AspNetCore.Components.Forms;

namespace Emblazor.Forms;

/// <summary>One field registered with a form: how to bind its posted value(s) onto the model.</summary>
internal sealed class FormField(string name, FieldIdentifier identifier, FormField.Binder bind)
{
    /// <summary>Binds the field's posted value(s), returning why it couldn't.</summary>
    public delegate Task<string?> Binder(IFormCollection form);

    public string Name { get; } = name;

    public FieldIdentifier Identifier { get; } = identifier;

    public bool Disabled { get; set; }

    public Task<string?> BindAsync(IFormCollection form) => bind(form);
}

/// <summary>
/// Cascaded by <see cref="EForm"/> to its fields. Only registered fields are ever bound, so a posted
/// value can never reach a property the form doesn't declare.
/// </summary>
internal sealed class EFormContext
{
    private readonly Dictionary<string, FormField> _fields = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _attempted = new(StringComparer.Ordinal);
    private readonly HashSet<FieldIdentifier> _conversionFailures = [];
    private ValidationMessageStore _store;

    private readonly IServiceProvider _services;

    public EFormContext(EditContext editContext, EmblazorStrings strings, IServiceProvider services)
    {
        _services = services;
        EditContext = editContext;
        Strings = strings;
        _store = new ValidationMessageStore(editContext);
    }

    public EditContext EditContext { get; private set; }

    public EmblazorStrings Strings { get; }

    public ActionFormOutlet ActionForms { get; } = new();

    public bool Submitted { get; private set; }

    public bool HasErrors => EditContext.GetValidationMessages().Any();

    public void Reset(EditContext editContext)
    {
        EditContext = editContext;
        _store = new ValidationMessageStore(editContext);
    }

    public void Register(FormField field)
    {
        if (_fields.TryGetValue(field.Name, out var existing) && existing != field)
        {
            throw new InvalidOperationException($"Two fields in this form use the name '{field.Name}'. Bind each field to a different property or give it a unique Name.");
        }

        _fields[field.Name] = field;
    }

    public void Unregister(FormField field)
    {
        if (_fields.TryGetValue(field.Name, out var existing) && existing == field)
        {
            _fields.Remove(field.Name);
        }
    }

    public async Task BindAsync(IFormCollection form)
    {
        Submitted = true;
        _store.Clear();
        _conversionFailures.Clear();
        _attempted.Clear();

        // Taken first: setting a value renders the page again, which can add, remove or disable fields.
        foreach (var field in _fields.Values.Where(f => !f.Disabled).ToArray())
        {
            var posted = form[field.Name];
            _attempted[field.Name] = posted.Count > 0 ? posted[0] : null;
            if (await field.BindAsync(form) is not { } error)
            {
                EditContext.NotifyFieldChanged(field.Identifier);
            }
            else
            {
                _store.Add(field.Identifier, error);
                _conversionFailures.Add(field.Identifier);
            }
        }
    }

    public async Task<bool> ValidateAsync(CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        await EditContext.ValidateAsync(cancellationToken);
#else
        EditContext.Validate();
        await Task.CompletedTask;
#endif
        ValidateNestedModels();
        return !HasErrors;
    }

    // DataAnnotations validates the form's model only, not the objects a field reaches through it.
    private void ValidateNestedModels()
    {
        var nested = _fields.Values
            .Where(f => !f.Disabled)
            .Select(f => f.Identifier.Model)
            .Where(model => model != EditContext.Model && model is not IComponent)
            .Distinct(ReferenceEqualityComparer.Instance);
        foreach (var model in nested)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model, _services, items: null), results, validateAllProperties: true);
            foreach (var result in results)
            {
                var message = result.ErrorMessage ?? Strings.InvalidValue;
                foreach (var member in result.MemberNames.DefaultIfEmpty(""))
                {
                    var field = new FieldIdentifier(model, member);
                    if (!_conversionFailures.Contains(field) && !EditContext.GetValidationMessages(field).Contains(message))
                    {
                        _store.Add(field, message);
                    }
                }
            }
        }

        EditContext.NotifyValidationStateChanged();
    }

    public void AddError(FieldIdentifier field, string message)
    {
        _store.Add(field, message);
        EditContext.NotifyValidationStateChanged();
    }

    public string? AttemptedValue(string name) =>
        _conversionFailures.Count > 0 && _fields.TryGetValue(name, out var field) && _conversionFailures.Contains(field.Identifier)
            ? _attempted.GetValueOrDefault(name)
            : null;

    public IReadOnlyList<string> ErrorsFor(string name)
    {
        if (!Submitted || !_fields.TryGetValue(name, out var field))
        {
            return [];
        }

        // A value that didn't convert also fails [Required] and friends; the conversion error is the useful one.
        return _conversionFailures.Contains(field.Identifier)
            ? _store[field.Identifier].ToArray()
            : EditContext.GetValidationMessages(field.Identifier).ToArray();
    }

    /// <summary>Errors that belong to no registered field: form-level errors and errors for unbound properties.</summary>
    public IReadOnlyList<string> FormErrors()
    {
        if (!Submitted)
        {
            return [];
        }

        var remaining = EditContext.GetValidationMessages().ToList();
        foreach (var field in _fields.Values)
        {
            foreach (var message in EditContext.GetValidationMessages(field.Identifier))
            {
                remaining.Remove(message);
            }
        }

        return remaining;
    }

    public Dictionary<string, string[]> ErrorsByName()
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var field in _fields.Values)
        {
            var messages = ErrorsFor(field.Name);
            if (messages.Count > 0)
            {
                errors[field.Name] = [.. messages];
            }
        }

        var formErrors = FormErrors();
        if (formErrors.Count > 0)
        {
            errors[""] = [.. formErrors];
        }

        return errors;
    }
}
