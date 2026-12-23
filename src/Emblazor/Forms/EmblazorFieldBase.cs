using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Emblazor.Actions;
using Emblazor.Binding;
using Emblazor.Forms;
using Emblazor.Theming;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace Emblazor;

/// <summary>
/// Shared behavior of every input component. Inside an <see cref="EForm"/> a field registers with the
/// form, which binds and validates it. Standalone, it's a plain input, or with <see cref="OnChange"/> an
/// auto-saving field that posts its own value.
/// </summary>
public abstract partial class EmblazorFieldBase<TValue> : EmblazorComponentBase, IDisposable
{
    private FormField? _registration;
    private IReadOnlyList<string> _standaloneErrors = [];
    private string? _standaloneAttempt;
    private bool _hasStandaloneAttempt;

    /// <summary>The field's value. Use <c>@bind-Value</c> inside a form so the field can find its property.</summary>
    [Parameter] public TValue? Value { get; set; }

    /// <summary>Set by <c>@bind-Value</c>.</summary>
    [Parameter] public EventCallback<TValue> ValueChanged { get; set; }

    /// <summary>Set by <c>@bind-Value</c>. It names the field, for its label and validation.</summary>
    [Parameter] public Expression<Func<TValue>>? ValueExpression { get; set; }

    /// <summary>The input's name. Defaults to the bound expression, e.g. <c>Input.Email</c>.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>Help text shown under the field.</summary>
    [Parameter] public string? Hint { get; set; }

    /// <summary>
    /// Overrides whether the field is required; by default [Required] decides. <c>Required="true"</c> is also
    /// checked on the server, as [Required] is. <c>false</c> doesn't lift the server's [Required] check.
    /// </summary>
    [Parameter] public bool? Required { get; set; }

    /// <summary>Disables the field, which also keeps it from saving.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript,
    /// the field gets a Save button instead.
    /// </summary>
    [Parameter] public EventCallback<ValueChange<TValue>> OnChange { get; set; }

    [CascadingParameter] private EFormContext? FormContext { get; set; }

    [Inject] private ILogger<EmblazorFieldBase<TValue>> Logger { get; set; } = default!;

    [Inject] private IHostEnvironment Environment { get; set; } = default!;

    protected string InputId { get; private set; } = "";

    protected string HintId { get; private set; } = "";

    protected string ErrorId { get; private set; } = "";

    /// <summary>The name the value posts under. Null for a standalone field with no name.</summary>
    protected string? InputName { get; private set; }

    private protected FieldMetadata? Metadata { get; private set; }

    /// <summary>Whether the field shows a value nobody can change here, for the fields that offer it.</summary>
    private protected virtual bool IsReadOnly => false;

    private protected abstract string ComponentName { get; }

    protected bool InForm => FormContext is not null;

    protected bool IsRequired => Required ?? Metadata?.IsRequired ?? false;

    protected string? EffectiveLabel => Label ?? Metadata?.Label;

    protected IReadOnlyList<string> Errors => FormContext is not null && InputName is not null
        ? FormContext.ErrorsFor(InputName)
        : _standaloneErrors;

    protected bool HasErrors => Errors.Count > 0;

    protected bool HasStandaloneAction => OnChange.HasDelegate && FormContext is null;

    protected string? StandaloneFormId => HasStandaloneAction ? ActionForm.IdFor(StandaloneFormName) : null;

    protected string? DescribedBy => Css.Join(Passed("aria-describedby"), Hint is null ? null : HintId, ErrorId);

    /// <summary>The text to put in the input: what the user last typed if it failed to convert, otherwise the value.</summary>
    protected string? CurrentInputValue
    {
        get
        {
            if (FormContext is not null && InputName is not null && FormContext.AttemptedValue(InputName) is { } attempted)
            {
                return attempted;
            }

            return _hasStandaloneAttempt ? _standaloneAttempt : FormatValue(Value);
        }
    }

    /// <summary>Native constraint attributes derived from the bound property's DataAnnotations.</summary>
    protected IReadOnlyDictionary<string, object>? Constraints => Metadata?.Constraints;

    /// <summary>
    /// Attributes for the input element: constraints from DataAnnotations, then the consumer's own attributes
    /// (which win). Field components put <c>AdditionalAttributes</c> on the input, where they're most useful.
    /// </summary>
    protected IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var merged = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            if (Constraints is not null)
            {
                foreach (var (name, value) in Constraints)
                {
                    merged[name] = value;
                }
            }

            if (IsRequired)
            {
                merged["required"] = true;
            }
            else
            {
                merged.Remove("required");
            }

            if (AdditionalAttributes is not null)
            {
                foreach (var (name, value) in AdditionalAttributes)
                {
                    if (!string.Equals(name, "class", StringComparison.OrdinalIgnoreCase))
                    {
                        merged[name] = value;
                    }
                }
            }

            return merged;
        }
    }

    /// <summary>A <c>class</c> passed as an unmatched attribute; it goes to the input with the other attributes.</summary>
    protected string? InputExtraClass => AdditionalAttributes?.GetValueOrDefault("class") as string;

    /// <summary>The root element's classes: theme, instance slot, then <see cref="EmblazorComponentBase.Class"/>.</summary>
    protected string? FieldRootClass(string? themeSlot, string? instanceSlot) => Css.Join(themeSlot, instanceSlot, Class);

    private string StandaloneFormName => $"{ComponentName.ToLowerInvariant()}-{SafeName().Replace(InputName ?? "", "-")}";

    protected virtual string? FormatValue(TValue? value) => ValueConverter.ToInputValue(value);

    /// <summary>Converts the posted value(s). Override for multi-value fields.</summary>
    protected virtual bool TryParse(StringValues posted, out TValue? value, out string? error)
    {
        var input = posted.Count > 0 ? posted[0] : null;
        if (ValueConverter.TryConvert(input, typeof(TValue), out var converted))
        {
            value = (TValue?)converted;
            error = null;
            return true;
        }

        value = default;
        error = Strings.InvalidValue;
        return false;
    }

    private string _generatedId = "";

    protected override void OnInitialized() => _generatedId = NewId(ComponentName.ToLowerInvariant());

    protected override void OnParametersSet()
    {
        InputId = Passed("id") ?? _generatedId;
        HintId = InputId + "-hint";
        ErrorId = InputId + "-error";

        FieldIdentifier? identifier = ValueExpression is null ? null : FieldIdentifier.Create(ValueExpression);
        Metadata = identifier is { } id ? FieldMetadata.For(id.Model.GetType(), id.FieldName) : null;
        InputName = Name ?? (ValueExpression is null ? null : AccessorText.Format(ValueExpression));

        if (FormContext is null)
        {
            if (OnChange.HasDelegate && InputName is null)
            {
                throw new InvalidOperationException($"A {ComponentName} with OnChange needs a Name or @bind-Value so its value can be posted.");
            }

            return;
        }

        if (identifier is null || InputName is null)
        {
            throw new InvalidOperationException($"A {ComponentName} inside an EForm needs @bind-Value (or Value and ValueExpression) so the form knows which property it edits.");
        }

        if (_registration is null || _registration.Name != InputName || !_registration.Identifier.Equals(identifier.Value))
        {
            if (_registration is not null)
            {
                FormContext.Unregister(_registration);
            }

            _registration = new FormField(InputName, identifier.Value, BindToModelAsync);
            FormContext.Register(_registration);
        }

        if (!Disabled && !IsReadOnly && !ValueChanged.HasDelegate && PublicSetterOf(identifier.Value) is null)
        {
            throw new InvalidOperationException($"A {ComponentName} inside an EForm can't set '{identifier.Value.FieldName}', which has no public setter. Use @bind-Value, or add ValueChanged.");
        }

        _registration.Disabled = Disabled || IsReadOnly;
    }

    /// <summary>Looks up whatever parsing the posted value needs to wait for, such as the object a key stands for.</summary>
    private protected virtual Task PrepareParseAsync(StringValues posted) => Task.CompletedTask;

    /// <summary>Converts this field's part of a posted form. File fields read <see cref="IFormCollection.Files"/>.</summary>
    private protected virtual bool TryParsePosted(IFormCollection form, out TValue? value, out string? error) =>
        TryParse(form[InputName!], out value, out error);

    private string? ParameterError(TValue? value)
    {
        if (IsMissing(value))
        {
            return Required == true ? Strings.Required : null;
        }

        return OutOfBounds(value!);
    }

    /// <summary>Whether <c>Required="true"</c> rejects the value, matching what the native input rejects.</summary>
    private protected virtual bool IsMissing(TValue? value) => value switch
    {
        null => true,
        string text => text.Length == 0,
        _ => false,
    };

    /// <summary>Why the component's own bounds reject a value, which the browser checks too but a crafted post skips.</summary>
    private protected virtual string? OutOfBounds(TValue value) => null;

    private async Task<string?> BindToModelAsync(IFormCollection form)
    {
        await PrepareParseAsync(form[InputName!]);
        if (!TryParsePosted(form, out var value, out var error))
        {
            return error ?? Strings.InvalidValue;
        }

        // The property's own attributes are left to validation, which reports them with their own messages.
        if (ParameterError(value) is { } rejected && Metadata?.Validate(value) is not { Count: > 0 })
        {
            return rejected;
        }

        // @bind-Value's setter reaches fields and non-public properties, which reflection from here shouldn't.
        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(value);
        }
        else
        {
            var id = _registration!.Identifier;
            PublicSetterOf(id)!.SetValue(id.Model, value);
        }

        return null;
    }

    private static PropertyInfo? PublicSetterOf(FieldIdentifier field) =>
        field.Model.GetType().GetProperty(field.FieldName) is { SetMethod.IsPublic: true } property ? property : null;

    /// <summary>The hidden form a standalone auto-saving field posts through; render it next to the input.</summary>
    protected RenderFragment? StandaloneActionForm => HasStandaloneAction
        ? ActionFormFragment(StandaloneFormName, HandleChangeAsync, ComponentName, Name is not null, refreshAfterPlainPost: true)
        : null;

    private async Task HandleChangeAsync(EmblazorAction action)
    {
        if (Disabled)
        {
            RefuseDisabled();
            return;
        }

        if (IsReadOnly)
        {
            PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, Strings.FieldReadOnly));
            return;
        }

        var posted = action.Form[InputName!];
        _hasStandaloneAttempt = true;
        _standaloneAttempt = posted.Count > 0 ? posted[0] : null;

        IReadOnlyList<string> errors;
        await PrepareParseAsync(posted);
        if (!TryParse(posted, out var value, out var conversionError))
        {
            errors = [conversionError ?? Strings.InvalidValue];
        }
        else
        {
            errors = Metadata?.Validate(value) ?? [];
            if (errors.Count == 0 && ParameterError(value) is { } rejected)
            {
                errors = [rejected];
            }

            if (errors.Count == 0)
            {
                var change = new ValueChange<TValue>(InputName!, value);
                await OnChange.InvokeAsync(change);
                errors = change.Errors;
            }

            if (errors.Count == 0)
            {
                _hasStandaloneAttempt = false;
                Value = value;
            }
        }

        _standaloneErrors = errors;
        PageRequest.SetResult(errors.Count > 0
            ? ActionResponse.Invalid(new Dictionary<string, string[]> { [InputName!] = [.. errors] })
            : ActionResponse.Success(new { value = FormatValue(value) }));
    }

    public virtual void Dispose()
    {
        if (_registration is not null)
        {
            FormContext?.Unregister(_registration);
        }
    }

    [GeneratedRegex("[^A-Za-z0-9_-]")]
    private static partial Regex SafeName();
}
