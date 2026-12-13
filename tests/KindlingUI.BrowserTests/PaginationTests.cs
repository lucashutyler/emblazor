namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class PaginationTests(SampleServer server)
{
    [Fact]
    public async Task A_targeted_pager_swaps_in_the_region_and_itself_for_the_new_page_without_loading_the_page()
    {
        var page = await server.OpenAsync("/components/pagination");
        var loads = new List<string>();
        var regions = new List<string>();
        page.Request += (_, request) =>
        {
            if (request.ResourceType == "document" || (request.Headers.TryGetValue("accept", out var accept) && accept.Contains("blazor-enhanced-nav")))
            {
                loads.Add(request.Url);
            }
            if (request.Headers.TryGetValue("kindling-region", out var region))
            {
                regions.Add(region);
            }
        };
        var list = page.Locator("[data-k-id='kregion-people'] li");
        var pager = page.Locator("[data-k-id='kpagination-people']");
        var firstOnPageOne = await list.First.InnerTextAsync();

        await pager.Locator("a[rel='next']").ClickAsync();

        await Assertions.Expect(pager.Locator("a[aria-current='page']")).ToHaveTextAsync("2");
        await Assertions.Expect(list.First).Not.ToHaveTextAsync(firstOnPageOne);
        Assert.EndsWith("/components/pagination?page=2", page.Url);
        Assert.Equal(["kregion-people kpagination-people"], regions);
        Assert.Empty(loads);

        await pager.Locator("[data-k-page-role='first'] a").ClickAsync();

        await Assertions.Expect(list.First).ToHaveTextAsync(firstOnPageOne);
        await Assertions.Expect(page).Not.ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"page=2"));
        Assert.Empty(server.ErrorsOn(page));
    }
}
