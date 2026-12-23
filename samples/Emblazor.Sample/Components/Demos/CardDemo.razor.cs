using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class CardDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private void Renew() => Toasts.Success("Renewed for another year.");
}
