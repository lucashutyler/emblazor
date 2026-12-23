using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class FormDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private SignupInput Signup { get; } = new();

    private FeedbackInput Feedback { get; } = new();

    private TransferInput Transfer { get; } = new();

    private async Task SignUpAsync(FormSubmission submission)
    {
        await Task.Delay(400);
        if (Signup.Email?.Equals("taken@example.com", StringComparison.OrdinalIgnoreCase) == true)
        {
            submission.AddError(() => Signup.Email, "That email is already registered.");
            return;
        }

        Toasts.Success($"Welcome aboard, {Signup.Name}!", "Account created");
    }

    private void SendFeedback(FormSubmission submission) => Toasts.Success("Thanks for the feedback.");

    private void Move(FormSubmission submission)
    {
        if (string.Equals(Transfer.From, Transfer.To, StringComparison.OrdinalIgnoreCase))
        {
            submission.AddError("Pick two different teams.");
            return;
        }

        Toasts.Info($"Moved the project from {Transfer.From} to {Transfer.To}.");
    }

    private sealed class SignupInput
    {
        [Required, StringLength(40, MinimumLength = 2)]
        public string? Name { get; set; }

        [Required, EmailAddress]
        public string? Email { get; set; }

        [Required, StringLength(100, MinimumLength = 8)]
        public string? Password { get; set; }
    }

    private sealed class FeedbackInput
    {
        [Required, StringLength(500)]
        public string? Message { get; set; }
    }

    private sealed class TransferInput
    {
        [Required, Display(Name = "From team")]
        public string? From { get; set; }

        [Required, Display(Name = "To team")]
        public string? To { get; set; }
    }
}
