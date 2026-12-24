using Emblazor.Sample.Gallery;

namespace Emblazor.BrowserTests;

/// <summary>The gallery's pages as theory data.</summary>
internal static class DemoRoutes
{
    public static TheoryData<string> All() => new(Paths().Prepend("/"));

    public static TheoryData<string> WithSidebar() => new(Paths());

    private static IEnumerable<string> Paths() => DemoCatalog.All.Select(entry => entry.Route).Prepend(DemoCatalog.KitchenSinkRoute);
}
