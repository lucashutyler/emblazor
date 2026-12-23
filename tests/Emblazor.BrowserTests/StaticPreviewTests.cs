namespace Emblazor.BrowserTests;

[Collection(nameof(StaticPreviewServer))]
public sealed class StaticPreviewTests(StaticPreviewServer server)
{
    private const string Grid = "[data-e-id='egrid-people']";
    private const string NotSaved = "This is a static preview with no server, so changes aren't saved. They last until you reload the page.";
    private const string NeedsServer = "This needs a server, and this static preview doesn't have one.";

    private static ILocator Cell(IPage page, int key, string column) =>
        page.Locator($"{Grid} tr[data-e-key='{key}'] td[data-e-col='{column}']");

    [Fact]
    public async Task Cell_edits_show_and_sort_by_their_new_values_without_a_request_and_the_first_says_nothing_is_saved()
    {
        var page = await server.OpenAsync("/probe/grid");
        var posts = new List<string>();
        page.Request += (_, request) => { if (request.Method == "POST") { posts.Add(request.Url); } };

        foreach (var (key, salary) in new[] { (5, "399000"), (6, "65000") })
        {
            var cell = Cell(page, key, "Salary");
            await cell.DblClickAsync();
            await cell.Locator("input").FillAsync(salary);
            await cell.Locator("input").PressAsync("Enter");
            await Assertions.Expect(cell).ToHaveAttributeAsync("data-e-value", salary);
        }

        await Assertions.Expect(Cell(page, 5, "Salary")).ToHaveTextAsync("$399,000");
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("[data-e-toast][data-level=info]")).ToContainTextAsync(NotSaved);
        await page.Locator($"{Grid} th[data-e-col='Salary'] a").ClickAsync();
        await page.Locator($"{Grid} th[data-e-col='Salary'] a").ClickAsync();
        await Assertions.Expect(page.Locator($"{Grid} tbody tr[data-e-key]").First).ToHaveAttributeAsync("data-e-key", "5");
        Assert.Empty(posts);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_templated_cell_edit_says_it_needs_a_server_and_keeps_the_old_value()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, 7, "Active");
        var before = await cell.GetAttributeAsync("data-e-value");
        var text = await cell.InnerTextAsync();

        await cell.DblClickAsync();
        await cell.Locator("input[type=checkbox]").ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=warning]")).ToContainTextAsync(NeedsServer);
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-e-value", before!);
        await Assertions.Expect(cell).ToHaveTextAsync(text);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_form_submit_keeps_its_input_and_says_it_needs_a_server()
    {
        var page = await server.OpenAsync("/");
        var posts = new List<string>();
        page.Request += (_, request) => { if (request.Method == "POST") { posts.Add(request.Url); } };
        var form = page.Locator("form#eform-teammate-form");

        await form.Locator("input[name='Teammate.Name']").FillAsync("Grace Hopper");
        await form.Locator("input[name='Teammate.Salary']").FillAsync("90000");
        await form.GetByRole(AriaRole.Button, new() { Name = "Add to team" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=warning]")).ToContainTextAsync(NeedsServer);
        await Assertions.Expect(form.Locator("input[name='Teammate.Name']")).ToHaveValueAsync("Grace Hopper");
        Assert.Empty(posts);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Filtering_a_server_grid_says_it_needs_a_server_and_keeps_the_typed_text()
    {
        var page = await server.OpenAsync("/probe/grid");
        var filter = page.Locator("[data-e-id='egrid-paged'] [data-e-filter='Name']");

        await filter.PressSequentiallyAsync("ada");

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=warning]")).ToContainTextAsync(NeedsServer);
        await Assertions.Expect(filter).ToHaveValueAsync("ada");
        Assert.DoesNotContain("paged.q.Name", page.Url);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Paging_a_targeted_list_says_it_needs_a_server_and_stays_on_the_page()
    {
        var page = await server.OpenAsync("/components/pagination");
        var first = await page.Locator("[data-e-id='eregion-people'] li").First.InnerTextAsync();

        await page.Locator("[data-e-id='epagination-people'] a[rel='next']").ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=warning]")).ToContainTextAsync(NeedsServer);
        await Assertions.Expect(page.Locator("[data-e-id='eregion-people'] li").First).ToHaveTextAsync(first);
        Assert.DoesNotContain("page=2", page.Url);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_server_search_says_in_the_list_that_it_needs_a_server()
    {
        var page = await server.OpenAsync("/probe/autocomplete");
        var person = page.Locator("[data-e=autocomplete]:has([data-e-value][name='Input.PersonId'])");

        await person.Locator("[role=combobox]").PressSequentiallyAsync("grace");

        await Assertions.Expect(person.Locator("[data-e-status]")).ToHaveTextAsync(NeedsServer);
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(0);
        Assert.Empty(server.ErrorsOn(page));
    }
}
