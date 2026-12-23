using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class AppShellPreview
{
    [Parameter] public string? Section { get; set; }

    private string[] Segments => (Section ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);

    private string CurrentTitle => Segments.Length == 0 ? "Dashboard" : Titled(Segments[^1]);

    private IEnumerable<(string Href, string Text)> Trail =>
        Segments.Select((segment, i) => ("/components/app-shell/preview/" + string.Join('/', Segments[..(i + 1)]), Titled(segment)));

    private static string Titled(string segment) => char.ToUpperInvariant(segment[0]) + segment[1..];
}
