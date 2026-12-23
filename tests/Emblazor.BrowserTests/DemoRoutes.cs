using Emblazor.Sample.Gallery;

namespace Emblazor.BrowserTests;

/// <summary>The gallery's pages as theory data. A page that a known bug breaks is skipped with a link to its issue.</summary>
internal static class DemoRoutes
{
    public const string Issue = "https://github.com/lucashutyler/emblazor/issues/";

    public static IEnumerable<TheoryDataRow<string>> All() => Skipping(0, []);

    public static IEnumerable<TheoryDataRow<string>> Skipping(int issue, string[] broken) =>
        WithSidebarSkipping(issue, broken).Prepend(new TheoryDataRow<string>("/"));

    public static IEnumerable<TheoryDataRow<string>> WithSidebarSkipping(int issue, string[] broken) =>
        from route in DemoCatalog.All.Select(entry => entry.Route).Prepend(DemoCatalog.KitchenSinkRoute)
        select new TheoryDataRow<string>(route) { Skip = broken.Contains(route) ? $"{Issue}{issue}" : null };
}
