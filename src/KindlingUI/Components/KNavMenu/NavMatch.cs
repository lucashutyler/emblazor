using Microsoft.AspNetCore.Components.Routing;

namespace KindlingUI;

/// <summary>Decides whether a link points at the current page, the way Blazor's NavLink does, comparing paths only.</summary>
internal static class NavMatch
{
    public static bool IsCurrent(NavigationManager navigation, string href, NavLinkMatch match)
    {
        var target = PathOf(navigation.ToAbsoluteUri(href).AbsoluteUri);
        var current = PathOf(navigation.Uri);
        if (string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return match == NavLinkMatch.Prefix && current.StartsWith(target + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static string PathOf(string uri)
    {
        var end = uri.IndexOfAny(['?', '#']);
        var path = end < 0 ? uri : uri[..end];
        return path.TrimEnd('/');
    }
}
