using System.ComponentModel.DataAnnotations;
using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class RadioGroupDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private static readonly int[] Scores = [1, 2, 3, 4, 5];

    private SurveyInput Survey { get; } = new();

    private void Submit(FormSubmission submission) =>
        Toasts.Success($"Thanks! {Survey.Department}, rated {Survey.Rating}, by {Survey.Contact}.");

    private void SaveShipping(ValueChange<string> change) => Toasts.Success($"Shipping: {change.Value}.");

    public sealed class SurveyInput
    {
        [Display(Name = "Your department")]
        public Department Department { get; set; }

        [Required, Display(Name = "How was onboarding?")]
        public int? Rating { get; set; }

        [Required(ErrorMessage = "Choose how we should contact you."), Display(Name = "Contact me by")]
        public string? Contact { get; set; }
    }
}
