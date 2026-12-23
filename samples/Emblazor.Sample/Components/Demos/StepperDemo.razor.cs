using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class StepperDemo
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private readonly HireData _hire = new();
    private readonly ConfirmInput _confirm = new();

    private void Finish(FormSubmission submission)
    {
        var (profile, role) = (_hire.Profile, _hire.Role);
        if (!IsValid(profile) || !IsValid(role))
        {
            submission.AddError("Some earlier answers are missing or invalid. Go back and check them.");
            return;
        }

        Toasts.Success($"{profile.Name} joins {role.Team} as {role.Title}.", "Welcome aboard");
        Navigation.NavigateTo(Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
        {
            ["hire.step"] = null,
            ["hire.data"] = null,
        }));
    }

    private static bool IsValid(object input) =>
        Validator.TryValidateObject(input, new ValidationContext(input), null, validateAllProperties: true);

    private sealed class HireData
    {
        public ProfileInput Profile { get; set; } = new();

        public RoleInput Role { get; set; } = new();
    }

    private sealed class ProfileInput
    {
        [Required, StringLength(60, MinimumLength = 2), Display(Name = "Full name")]
        public string? Name { get; set; }

        [Required, EmailAddress, Display(Name = "Email")]
        public string? Email { get; set; }
    }

    private sealed class RoleInput
    {
        [Required, StringLength(60, MinimumLength = 2), Display(Name = "Job title")]
        public string? Title { get; set; }

        [Required, StringLength(40), Display(Name = "Team")]
        public string? Team { get; set; }
    }

    private sealed class ConfirmInput
    {
        [StringLength(200), Display(Name = "Anything we should know?")]
        public string? Note { get; set; }
    }
}
