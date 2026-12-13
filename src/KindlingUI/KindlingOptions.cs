namespace KindlingUI;

/// <summary>Application-wide KindlingUI settings, configured through <c>AddKindlingUI(options => ...)</c>.</summary>
public sealed class KindlingOptions
{
    /// <summary>The theme every component uses unless a <see cref="KThemeProvider"/> overrides it.</summary>
    public KindlingTheme Theme { get; set; } = KindlingThemes.Default;

    /// <summary>Built-in text shown by components, for localization.</summary>
    public KindlingStrings Strings { get; set; } = new();

    /// <summary>
    /// For pages exported to a static host, such as a demo on GitHub Pages, where nothing can answer a POST.
    /// Actions send no request. One whose change the browser already shows, such as a grid cell edit, succeeds
    /// until the page reloads, with a notice that nothing was saved; one that needs a result from the server says
    /// so. Never set it for an app with a server behind it: its changes would look saved and be lost. A static host
    /// can't send the header Blazor's enhanced navigation needs either, so also put <c>data-enhance-nav="false"</c>
    /// on the page's <c>&lt;body&gt;</c>.
    /// </summary>
    public bool StaticPreview { get; set; }
}
