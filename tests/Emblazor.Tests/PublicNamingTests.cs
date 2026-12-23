namespace Emblazor.Tests;

public sealed class PublicNamingTests
{
    // Microsoft.AspNetCore.Components.QuickGrid's public types, which an app may import beside Emblazor's.
    private static readonly string[] QuickGridNames =
    [
        "Align", "ColumnBase", "GridItemsProvider", "GridItemsProviderRequest", "GridItemsProviderResult", "GridSort",
        "PaginationState", "Paginator", "PropertyColumn", "QuickGrid", "SortDirection", "SortedProperty", "TemplateColumn",
    ];

    [Fact]
    public void No_public_type_shares_a_name_with_one_of_QuickGrids()
    {
        var names = typeof(EGrid<>).Assembly.GetExportedTypes().Select(type => type.Name.Split('`')[0]);

        Assert.Empty(names.Intersect(QuickGridNames));
    }
}
