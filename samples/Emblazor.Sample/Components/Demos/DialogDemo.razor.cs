using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class DialogDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "welcome")] private int? Welcome { get; set; }

    private bool ShowWelcome => Welcome == 1;

    private InviteInput Invite { get; } = new();

    private ReleaseInput Release { get; } = new();

    private void SendInvite(FormSubmission submission)
    {
        if (Invite.Email?.EndsWith("@blocked.example", StringComparison.OrdinalIgnoreCase) == true)
        {
            submission.AddError(() => Invite.Email, "That domain can't receive invites.");
            return;
        }

        Toasts.Success($"Invite sent to {Invite.Email}.");
    }

    private void Publish() => Toasts.Success("v1.0.0 is live.", "Published");

    private sealed class ReleaseInput;

    private sealed class InviteInput
    {
        [Required, EmailAddress]
        public string? Email { get; set; }
    }
}
