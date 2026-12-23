using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class MenuDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;
    [Inject] private PeopleStore People { get; set; } = default!;

    private async Task Publish()
    {
        await Task.Delay(400);
        Toasts.Success("Published.");
    }

    private void Duplicate() => Toasts.Info("Duplicated.");

    private void Lock() => Toasts.Warning("Locked.");

    private void Delete() => Toasts.Success("Deleted.", "Done");

    private void Email(int id) => Toasts.Success($"Sent a welcome email to {People.Find(id)?.Name ?? "nobody"}.");
}
