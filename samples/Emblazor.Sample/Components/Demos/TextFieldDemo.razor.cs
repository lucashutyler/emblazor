using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class TextFieldDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private static string? Saved;

    private string Nickname => Saved ?? "blazer";

    private void SaveNickname(ValueChange<string?> change)
    {
        if (change.Value is not { Length: >= 3 } value)
        {
            change.Reject("Use at least three characters.");
            return;
        }

        Saved = value;
        Toasts.Success($"Nickname saved as {value}.");
    }
}
