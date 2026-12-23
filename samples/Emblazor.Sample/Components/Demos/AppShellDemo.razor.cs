using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class AppShellDemo
{
    private static readonly Microsoft.AspNetCore.Components.RouteData PreviewSource = new(typeof(AppShellPreview), new Dictionary<string, object?>());
}
