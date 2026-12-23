using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class TooltipDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private void Archive() => Toasts.Success("Conversation archived.");
}
