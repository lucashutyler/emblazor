namespace KindlingUI.Tests;

public sealed class PaginationTests : KindlingTestContext
{
    private IRenderedComponent<KPagination> RenderPage(int page, int total = 100, int pageSize = 10, string queryKey = "page", int window = 2) =>
        Render<KPagination>(p => p
            .Add(x => x.Page, page)
            .Add(x => x.TotalItems, total)
            .Add(x => x.PageSize, pageSize)
            .Add(x => x.QueryKey, queryKey)
            .Add(x => x.Window, window));

    [Fact]
    public void A_single_page_renders_no_navigation()
    {
        var rendered = RenderPage(1, total: 8);

        Assert.Empty(rendered.FindAll("nav"));
    }

    [Fact]
    public void The_current_page_is_marked_and_links_carry_the_page_in_the_query_string()
    {
        var rendered = RenderPage(4);

        var current = rendered.Find("a[aria-current='page']");
        Assert.Equal("4", current.TextContent);
        Assert.EndsWith("?page=5", rendered.Find("[data-k-page-role='next'] a").GetAttribute("href"));
        Assert.Equal("next", rendered.Find("[data-k-page-role='next'] a").GetAttribute("rel"));
        Assert.DoesNotContain("page=", rendered.Find("[data-k-page-role='first'] a").GetAttribute("href"));
    }

    [Fact]
    public void Links_that_go_nowhere_are_disabled_spans()
    {
        var rendered = RenderPage(1);

        Assert.Equal("true", rendered.Find("[data-k-page-role='first'] span").GetAttribute("aria-disabled"));
        Assert.Equal("true", rendered.Find("[data-k-page-role='previous'] span").GetAttribute("aria-disabled"));
        Assert.Empty(rendered.FindAll("[data-k-page-role='previous'] a"));
    }

    [Fact]
    public void Pages_outside_the_window_collapse_into_ellipses()
    {
        var rendered = RenderPage(10, total: 200, window: 1);

        var numbers = rendered.FindAll("a[aria-label]").Select(a => a.TextContent).ToList();
        Assert.Equal(["1", "9", "10", "11", "20"], numbers);
        Assert.Equal(2, rendered.FindAll("[aria-hidden='true']").Count(e => e.TextContent == "…"));
    }

    [Fact]
    public void A_custom_query_key_lets_two_lists_page_independently()
    {
        var rendered = RenderPage(1, queryKey: "orders");

        Assert.EndsWith("?orders=2", rendered.Find("[data-k-page-role='next'] a").GetAttribute("href"));
    }

    [Fact]
    public void A_page_beyond_the_last_is_clamped()
    {
        var rendered = RenderPage(99);

        Assert.Equal("10", rendered.Find("a[aria-current='page']").TextContent);
    }
}
