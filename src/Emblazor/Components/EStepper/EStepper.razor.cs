using System.Globalization;
using Emblazor.Actions;
using Microsoft.AspNetCore.WebUtilities;

namespace Emblazor;

/// <summary>
/// A step indicator and the current step's content. The current step lives in the URL
/// (<c>?{Name}.step=</c>), so Back and Next are plain links and the stepper works without JavaScript.
/// </summary>
public partial class EStepper : IDisposable
{
    private readonly List<EStep> _steps = [];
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

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public StepperClasses? Classes { get; set; }

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private string Id => FormNameFor("estepper", Name);

    private string StepKey => Name is null ? "step" : Name + ".step";

    internal bool Submits(string? formName) =>
        formName is not null && _steps.Count > 0 && _steps[CurrentIndex()].Form == formName;

    internal void AddStep(EStep step) => _steps.Add(step);

    internal void RemoveStep(EStep step) => _steps.Remove(step);

    protected override void OnParametersSet()
    {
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

    private int CurrentIndex()
    {
        var uri = Navigation.Uri;
        var queryStart = uri.IndexOf('?');
        if (queryStart < 0 || !QueryHelpers.ParseQuery(uri[queryStart..]).TryGetValue(StepKey, out var values) || values.Count != 1)
        {
            return 0;
        }

        var requested = values[0]!;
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
