using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class ButtonDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private async Task Greet()
    {
        await Task.Delay(400);
        Toasts.Success("Hello from the server.");
    }

    private void Purge() => Toasts.Warning("Cache purged.", "Done");

    private void Fail() => throw new InvalidOperationException("Something broke on purpose.");
}
