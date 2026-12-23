using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class TabsDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private void RefreshActivity() => Toasts.Success("Activity refreshed on the server.");
}
