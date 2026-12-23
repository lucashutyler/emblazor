namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class NoScriptTests(SampleServer server)
{
    private async Task<IPage> OpenWithoutScriptAsync(string path)
    {
        var context = await server.NewContextAsync(new() { JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync(path);
        return page;
    }

    [Fact]
    public async Task A_confirmed_button_asks_on_the_page_and_runs_only_when_confirmed()
    {
        var page = await OpenWithoutScriptAsync("/probe/confirm");

        await page.GetByRole(AriaRole.Button, new() { Name = "Wipe" }).ClickAsync();

        var question = page.Locator("[data-e-confirm-step]");
        await Assertions.Expect(question).ToContainTextAsync("Wipe everything?");
        await Assertions.Expect(page.GetByText("Wiped.")).ToHaveCountAsync(0);

        await question.GetByRole(AriaRole.Button, new() { Name = "Confirm" }).ClickAsync();

        await Assertions.Expect(page.GetByText("Wiped.")).ToBeVisibleAsync();
        await Assertions.Expect(question).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Cancelling_a_row_actions_question_leaves_the_row()
    {
        var page = await OpenWithoutScriptAsync("/probe/grid");
        var rows = page.Locator("[data-e-id='egrid-people'] tbody tr[data-e-key]");
        var before = await rows.CountAsync();

        await rows.First.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await page.Locator("[data-e-confirm-step]").GetByRole(AriaRole.Link, new() { Name = "Cancel" }).ClickAsync();

        await Assertions.Expect(rows).ToHaveCountAsync(before);
        await rows.First.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await page.Locator("[data-e-confirm-step]").GetByRole(AriaRole.Button, new() { Name = "Confirm" }).ClickAsync();
        await Assertions.Expect(rows).ToHaveCountAsync(before - 1);
    }

    [Fact]
    public async Task A_grids_filters_can_be_applied_with_a_visible_button()
    {
        var page = await OpenWithoutScriptAsync("/probe/grid");

        await page.Locator("[data-e-id='egrid-paged'] input[data-e-filter='Name']").FillAsync("ada");
        await page.Locator("[data-e-id='egrid-paged']").GetByRole(AriaRole.Button, new() { Name = "Apply filters" }).Locator("visible=true").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("paged\\.q\\.Name=ada"));
    }

    [Fact]
    public async Task A_server_search_takes_the_full_text_of_one_option()
    {
        var page = await OpenWithoutScriptAsync("/probe/autocomplete");
        var name = server.Data.People.Query().OrderBy(p => p.Id).First().Name;

        await page.GetByRole(AriaRole.Textbox, new() { Name = "Person" }).FillAsync(name);
        await page.Locator("form[data-e='form'] button[type=submit]", new() { HasText = "Save" }).ClickAsync();

        await Assertions.Expect(page.GetByText($"Saved {name} in")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("/components/document-editor")]
    [InlineData("/components/presentation")]
    public async Task A_document_tool_shows_no_controls_and_leaves_no_gap_for_them(string route)
    {
        await using var context = await server.NewContextAsync(new() { JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync(route);

        var reserved = page.Locator("[data-e-reserved]");
        Assert.NotEqual(0, await reserved.CountAsync());
        foreach (var element in await reserved.AllAsync())
        {
            Assert.Null(await element.BoundingBoxAsync());
        }
        await Assertions.Expect(page.Locator("[data-e-slide-page], [data-e='document-editor'] article").First).ToBeVisibleAsync();
    }
}
