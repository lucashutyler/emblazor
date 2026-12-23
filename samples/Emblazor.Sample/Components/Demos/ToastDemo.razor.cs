using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class ToastDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private async Task Many()
    {
        await Task.Delay(300);
        Toasts.Info("Building 3 projects…", "Deploy started");
        Toasts.Success("All 214 tests passed.", "Tests");
        Toasts.Success("Live at emblazor.example.", "Deployed");
    }

    private static void Throw() => throw new InvalidOperationException("The deploy script exploded.");
}
