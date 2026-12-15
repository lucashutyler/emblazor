namespace KindlingUI.Documents;

/// <summary>Which addresses a document may hold. The browser's <c>core/text/url.js</c> follows the same rules.</summary>
internal static class DocumentUrl
{
    private const int MaxLength = 2000;

    public static bool IsLink(string url) => IsAllowed(url, "http", "https", "mailto", "tel");

    public static bool IsImage(string url) => IsAllowed(url, "http", "https");

    private static bool IsAllowed(string url, params ReadOnlySpan<string> schemes)
    {
        // Browsers skip control characters and spaces when they look for a scheme, so "java\nscript:" would be one.
        if (url.Length is 0 or > MaxLength || url.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)))
        {
            return false;
        }

        var colon = url.IndexOf(':', StringComparison.Ordinal);
        if (colon < 0 || url.AsSpan(0, colon).IndexOfAny('/', '?', '#') >= 0)
        {
            return true;
        }

        foreach (var scheme in schemes)
        {
            if (url.AsSpan(0, colon).Equals(scheme, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
