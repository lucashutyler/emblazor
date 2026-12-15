using Microsoft.AspNetCore.Components;

namespace SampleProject.Components.Shared;

internal static class Icons
{
    public static RenderFragment Check { get; } = Svg("M5 12.5l4.5 4.5L19 7.5");
    public static RenderFragment Home { get; } = Svg("M4 11l8-7 8 7v8a1 1 0 0 1-1 1h-4v-6H9v6H5a1 1 0 0 1-1-1z");
    public static RenderFragment Folder { get; } = Svg("M3 7a2 2 0 0 1 2-2h4l2 2.5h8a2 2 0 0 1 2 2V17a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z");
    public static RenderFragment List { get; } = Svg("M9 6h11M9 12h11M9 18h11M4 6h.01M4 12h.01M4 18h.01");
    public static RenderFragment People { get; } = Svg("M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7zM3 20c0-3.5 2.5-5.5 6-5.5s6 2 6 5.5M16 4.5a3.5 3.5 0 0 1 0 6.5M18 15c2 .7 3 2.5 3 5");
    public static RenderFragment Settings { get; } = Svg("M4 7h9M19 7h1M4 17h1M11 17h9M16 9.5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5zM8 19.5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5z");

    private static RenderFragment Svg(string path) => builder =>
    {
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "viewBox", "0 0 24 24");
        builder.AddAttribute(2, "width", "18");
        builder.AddAttribute(3, "height", "18");
        builder.AddAttribute(4, "fill", "none");
        builder.AddAttribute(5, "stroke", "currentColor");
        builder.AddAttribute(6, "stroke-width", "1.8");
        builder.AddAttribute(7, "stroke-linecap", "round");
        builder.AddAttribute(8, "stroke-linejoin", "round");
        builder.AddAttribute(9, "aria-hidden", "true");
        builder.OpenElement(10, "path");
        builder.AddAttribute(11, "d", path);
        builder.CloseElement();
        builder.CloseElement();
    };
}
