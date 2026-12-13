namespace KindlingUI.Sample.Gallery;

/// <summary>The gallery visitor's chosen theme and color mode, kept in cookies so every page renders with them.</summary>
public sealed class GalleryPreferences(IHttpContextAccessor accessor)
{
    public const string ThemeCookie = "kindling-gallery-theme";
    public const string ModeCookie = "kindling-gallery-mode";

    public static IReadOnlyList<string> Modes { get; } = ["system", "light", "dark"];

    public KindlingTheme Theme =>
        KindlingThemes.All.FirstOrDefault(t => t.Name == Cookie(ThemeCookie)) ?? KindlingThemes.Default;

    public string Mode => Cookie(ModeCookie) is { } mode && Modes.Contains(mode) ? mode : "system";

    /// <summary>The CSS framework stylesheet the theme expects the app to load, as a consumer's app would.</summary>
    public string? FrameworkStylesheet => Theme.Name switch
    {
        "bootstrap" => "lib/bootstrap/bootstrap.min.css",
        "tailwind" => "css/tailwind.css",
        "shadcn" => "css/shadcn.css",
        _ => null,
    };

    public static string Label(KindlingTheme theme) => theme.Name switch
    {
        "bootstrap" => "Bootstrap",
        "tailwind" => "Tailwind",
        "shadcn" => "shadcn",
        _ => "Default",
    };

    private string? Cookie(string name) => accessor.HttpContext?.Request.Cookies[name];

    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/gallery/preferences", (HttpContext context, string? theme, string? mode, string? returnUrl) =>
        {
            var cookie = new CookieOptions { MaxAge = TimeSpan.FromDays(365), IsEssential = true, SameSite = SameSiteMode.Lax, HttpOnly = true };
            if (theme is not null && KindlingThemes.All.Any(t => t.Name == theme))
            {
                context.Response.Cookies.Append(ThemeCookie, theme, cookie);
            }

            if (mode is not null && Modes.Contains(mode))
            {
                context.Response.Cookies.Append(ModeCookie, mode, cookie);
            }

            return Results.LocalRedirect(IsLocal(returnUrl) ? returnUrl! : "/");
        });
    }

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}
