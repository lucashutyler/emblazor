using Microsoft.AspNetCore.WebUtilities;

namespace KindlingUI;

/// <summary>
/// The grid's state in the URL: <c>sort=Name</c> or <c>sort=-Name</c>, <c>page=2</c> and <c>q.Name=ada</c>,
/// each prefixed with the grid's Name when it has one. The URL is the only place this state lives.
/// </summary>
internal sealed record GridQuery(string Prefix, string? SortBy, bool Descending, int Page, IReadOnlyDictionary<string, string> Filters)
{
    public string SortKey => Prefix + "sort";

    public string PageKey => Prefix + "page";

    public string FilterKey(string column) => $"{Prefix}q.{column}";

    public static string PrefixFor(string? gridName) => gridName is null ? "" : gridName + ".";

    public static GridQuery Parse(string uri, string prefix)
    {
        var queryStart = uri.IndexOf('?');
        var values = queryStart < 0 ? [] : QueryHelpers.ParseQuery(uri[queryStart..]);

        string? sortBy = null;
        var descending = false;
        if (values.TryGetValue(prefix + "sort", out var sort) && sort.Count > 0 && !string.IsNullOrWhiteSpace(sort[0]))
        {
            var text = sort[0]!.Trim();
            descending = text.StartsWith('-');
            sortBy = descending ? text[1..] : text;
        }

        var page = 1;
        if (values.TryGetValue(prefix + "page", out var pageText) && int.TryParse(pageText, out var parsed) && parsed > 0)
        {
            page = parsed;
        }

        var filterPrefix = prefix + "q.";
        var filters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in values)
        {
            if (key.StartsWith(filterPrefix, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(value))
            {
                filters[key[filterPrefix.Length..]] = value.ToString().Trim();
            }
        }

        return new GridQuery(prefix, sortBy, descending, page, filters);
    }
}
