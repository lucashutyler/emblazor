using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class ChipDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private void Remove(Department department) => Toasts.Info($"Removed {OrgNode.DisplayName(department)}.");

    private static void RemoveLocked() => throw new InvalidOperationException("This tag is locked.");
}
