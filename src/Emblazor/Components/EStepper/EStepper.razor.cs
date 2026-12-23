using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Emblazor.Actions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.WebUtilities;

namespace Emblazor;

/// <summary>
/// A step indicator and the current step's content. The current step lives in the URL
/// (<c>?{Name}.step=</c>), so Back and Next are plain links and the stepper works without JavaScript.
/// With <see cref="Data"/>, what earlier steps collected travels in the URL too.
/// </summary>
public partial class EStepper : IDisposable
{
    private const int MaxDataLength = 4000;

    private readonly List<EStep> _steps = [];
    private object? _restored;
    private string? _registeredName;

    /// <summary>The <see cref="EStep"/> children.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Identifies the stepper on the page and prefixes its URL state. Required when a page has more than one stepper.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>
    /// Only steps before the current one can be visited from the indicator. The URL still decides the step, so
    /// validate the data earlier steps collected where it's used.
    /// </summary>
    [Parameter] public bool Linear { get; set; }

    /// <summary>Where Finish goes on the last step when that step has no <see cref="EStep.Form"/>. Without either, the last step shows no Finish button.</summary>
    [Parameter] public string? FinishHref { get; set; }

    /// <summary>
    /// An object that holds what the steps collect, such as one with a property per step's <c>EForm</c> model. A valid
    /// submit of a step's <see cref="EStep.Form"/> moves to the next step, unless <c>OnValidSubmit</c> navigated or added
    /// an error, and the object goes along: encrypted, in the URL (<c>?{Name}.data=</c>), for this user and page. The
    /// server keeps nothing. Its public properties with public setters are restored before the steps render, so read
    /// them through this object rather than keeping references to its parts. Anyone can skip to a later step by URL,
    /// so validate everything where it's used. Don't put passwords or large values here: a URL has limited room.
    /// </summary>
    [Parameter] public object? Data { get; set; }

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public StepperClasses? Classes { get; set; }

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [Inject] private IServiceProvider Services { get; set; } = default!;

    private string Id => FormNameFor("estepper", Name);

    private string StepKey => Name is null ? "step" : Name + ".step";

    private string DataKey => Name is null ? "data" : Name + ".data";

    internal bool Submits(string? formName) =>
        formName is not null && _steps.Count > 0 && _steps[CurrentIndex()].Form == formName;

    /// <summary>After a step's form was submitted with nothing wrong: on to the next step, with the data.</summary>
    internal void Advance()
    {
        var next = CurrentIndex() + 1;
        if (Data is null || next >= _steps.Count)
        {
            return;
        }

        var sealedData = DataProtector().Protect(JsonSerializer.Serialize(Data, Data.GetType()));
        if (sealedData.Length > MaxDataLength)
        {
            throw new InvalidOperationException(
                $"This EStepper's Data takes {sealedData.Length} characters of the URL, more than the {MaxDataLength} it allows. Carry less, such as keys instead of whole records.");
        }

        Navigation.NavigateTo(Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
        {
            [StepKey] = StepValue(next),
            [DataKey] = sealedData,
        }));
    }

    internal void AddStep(EStep step) => _steps.Add(step);

    internal void RemoveStep(EStep step) => _steps.Remove(step);

    protected override void OnParametersSet()
    {
        // Once per object: later renders must not undo what a submitted form has bound since.
        if (Data is not null && !ReferenceEquals(Data, _restored))
        {
            Restore(Data);
            _restored = Data;
        }

        // Claimed like a form name: two steppers without a Name would fight over the same query key.
        if (_registeredName == Id)
        {
            return;
        }

        if (_registeredName is not null)
        {
            PageRequest.UnregisterForm(_registeredName);
        }

        PageRequest.RegisterForm(Id, "EStepper", Name is not null);
        _registeredName = Id;
    }

    private string? Query(string key)
    {
        var uri = Navigation.Uri;
        var queryStart = uri.IndexOf('?');
        return queryStart >= 0 && QueryHelpers.ParseQuery(uri[queryStart..]).TryGetValue(key, out var values) && values.Count == 1 ? values[0] : null;
    }

    private IDataProtector DataProtector() => Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(
        "Emblazor.EStepper.Data", Id, new Uri(Navigation.Uri).AbsolutePath, HttpContext?.User.Identity?.Name ?? "");

    // The URL is untrusted: only what this server sealed is read. Anything else, or a key that has since expired,
    // leaves the object as the page made it.
    private void Restore(object data)
    {
        if (Query(DataKey) is not { } sealedData)
        {
            return;
        }

        object? carried;
        try
        {
            carried = JsonSerializer.Deserialize(DataProtector().Unprotect(sealedData), data.GetType());
        }
        catch (CryptographicException)
        {
            return;
        }

        foreach (var property in data.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetMethod?.IsPublic == true && property.SetMethod?.IsPublic == true && property.GetIndexParameters().Length == 0
                && property.GetCustomAttribute<JsonIgnoreAttribute>() is null)
            {
                property.SetValue(data, property.GetValue(carried));
            }
        }
    }

    private int CurrentIndex()
    {
        if (Query(StepKey) is not { } requested)
        {
            return 0;
        }

        for (var i = 0; i < _steps.Count; i++)
        {
            if (string.Equals(StepValue(i), requested, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return 0;
    }

    private string StepValue(int index) => _steps[index].Name ?? (index + 1).ToString(CultureInfo.InvariantCulture);

    private string HrefFor(int index) => Navigation.GetUriWithQueryParameter(StepKey, index == 0 ? null : StepValue(index));

    private static string FormIdFor(string formName) => ActionForm.IdFor(FormNameFor("eform", formName));

    private void EnsureUniqueStepNames()
    {
        var duplicate = _steps.Select((_, i) => StepValue(i)).GroupBy(v => v, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Two steps in this EStepper use the name '{duplicate.Key}'. Give each EStep a unique Name.");
        }
    }

    public void Dispose()
    {
        if (_registeredName is not null)
        {
            PageRequest.UnregisterForm(_registeredName);
        }
    }
}
