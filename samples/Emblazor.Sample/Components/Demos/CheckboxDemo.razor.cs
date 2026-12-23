using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class CheckboxDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private PreferencesInput Preferences { get; } = new();

    private void Save(FormSubmission submission) =>
        Toasts.Success($"Newsletter {OnOff(Preferences.Newsletter)}, beta {(Preferences.Beta is { } beta ? OnOff(beta) : "undecided")}, compact {OnOff(Preferences.Compact)}.");

    private void SaveNotifications(ValueChange<bool> change) => Toasts.Success($"Notifications {OnOff(change.Value)}.");

    private void SaveDigest(ValueChange<bool> change) => Toasts.Success($"Weekly digest {OnOff(change.Value)}.");

    private static string OnOff(bool value) => value ? "on" : "off";

    public sealed class PreferencesInput
    {
        [Display(Name = "Send me the newsletter")]
        public bool Newsletter { get; set; } = true;

        [Display(Name = "Join the beta")]
        public bool? Beta { get; set; }

        [Display(Name = "Compact layout")]
        public bool Compact { get; set; }

        [Range(typeof(bool), "true", "true", ErrorMessage = "Accept the terms to save."), Display(Name = "I accept the terms")]
        public bool Terms { get; set; }
    }
}
