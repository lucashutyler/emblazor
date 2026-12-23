namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class BrowserBaselineTests(SampleServer server)
{
    [Fact]
    public async Task Without_the_popover_API_what_rests_on_it_stays_as_HTML_and_nothing_throws()
    {
        var context = await server.NewContextAsync();
        await context.AddInitScriptAsync("for (const name of ['showPopover', 'hidePopover', 'togglePopover']) delete HTMLElement.prototype[name];");
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                errors.Add(message.Text);
            }
        };

        await page.GotoReadyAsync("/probe/autocomplete");
        await Assertions.Expect(page.Locator("select[name='Input.Department']")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("select[name='Input.Department']")).ToBeEnabledAsync();

        await page.GotoReadyAsync("/probe/overlays");
        await page.Locator("#copy").HoverAsync();
        await page.Locator("[data-e=alert] [data-e-dismiss]").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Design" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Removed Design");
        Assert.Empty(errors);
    }
}
