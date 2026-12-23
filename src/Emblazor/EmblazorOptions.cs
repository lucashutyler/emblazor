using System.Globalization;

namespace Emblazor;

/// <summary>Application-wide Emblazor settings, configured through <c>AddEmblazor(options => ...)</c>.</summary>
public sealed class EmblazorOptions
{
    /// <summary>The theme every component uses unless an <see cref="EThemeProvider"/> overrides it.</summary>
    public EmblazorTheme Theme { get; set; } = EmblazorThemes.Default;

    /// <summary>Built-in text shown by components, for localization.</summary>
    public EmblazorStrings Strings { get; set; } = new();

    /// <summary>
    /// The built-in text for a request's UI culture, for an app in more than one language. Called once per request,
    /// with <see cref="System.Globalization.CultureInfo.CurrentUICulture"/> set to the culture it's given, so an
    /// <c>IStringLocalizer</c> works too. When set, <see cref="Strings"/> isn't used.
    /// </summary>
    public Func<CultureInfo, EmblazorStrings>? StringsFor { get; set; }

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
