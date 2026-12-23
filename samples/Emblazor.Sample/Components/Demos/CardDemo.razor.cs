using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class CardDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private void Upgrade() => Toasts.Success("You're on the business plan now.");

    private void Cancel() => Toasts.Info("Your plan ends when the year does.");

    private void Renew() => Toasts.Success("Renewed for another year.");
}
