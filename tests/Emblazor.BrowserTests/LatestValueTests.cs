namespace Emblazor.BrowserTests;

/// <summary>Changes made faster than they save: the server ends up with what the page shows.</summary>
[Collection(nameof(SampleServer))]
public sealed class LatestValueTests(SampleServer server)
{
    private const string Inputs = "/probe/inputs";

    private static ILocator Switch(IPage page) => page.Locator("input[name=active][role=switch]");

    private static ILocator SwitchField(IPage page) => page.Locator("[data-e-field]:has(input[name=active])");

    private static Task ToggleAsync(IPage page) => Switch(page).EvaluateAsync("toggle => toggle.click()");

    private bool StoredActive => server.Data.People.Find(50)!.Active;

    [Fact]
    public async Task Toggling_a_switch_twice_before_it_has_saved_saves_the_second_value_too()
    {
        var page = await server.OpenAsync(Inputs);
        var wasOn = await Switch(page).IsCheckedAsync();
        var release = await page.HoldPostsAsync($"**{Inputs}");

        await ToggleAsync(page);
        await Assertions.Expect(SwitchField(page)).ToHaveAttributeAsync("data-state", "saving");
        await ToggleAsync(page);
        release.SetResult();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync([$"Saved active: {!wasOn}.", $"Saved active: {wasOn}."]);
        await Assertions.Expect(SwitchField(page)).ToHaveAttributeAsync("data-state", "saved");
        await Assertions.Expect(Switch(page)).ToBeCheckedAsync(new() { Checked = wasOn });
        Assert.Equal(wasOn, StoredActive);
    }

    [Fact]
    public async Task A_late_failure_does_not_undo_a_newer_change()
    {
        var page = await server.OpenAsync(Inputs);
        var wasOn = await Switch(page).IsCheckedAsync();
        var release = new TaskCompletionSource();
        var posts = 0;
        await page.RouteAsync($"**{Inputs}", async route =>
        {
            if (route.Request.Method == "POST" && Interlocked.Increment(ref posts) == 1)
            {
                await release.Task;
                await route.FulfillAsync(new() { Status = 500 });
                return;
            }

            await route.ContinueAsync();
        });

        await ToggleAsync(page);
        await Assertions.Expect(SwitchField(page)).ToHaveAttributeAsync("data-state", "saving");
        await ToggleAsync(page);
        await ToggleAsync(page);
        release.SetResult();

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=success]")).ToContainTextAsync($"Saved active: {!wasOn}.");
        await Assertions.Expect(Switch(page)).ToBeCheckedAsync(new() { Checked = !wasOn });
        Assert.Equal(!wasOn, StoredActive);
    }

    [Fact]
    public async Task Selecting_rows_faster_than_they_are_reported_reports_them_in_order()
    {
        var page = await server.OpenAsync("/probe/grid");
        var release = await page.HoldPostsAsync("**/probe/grid");
        var boxes = page.Locator("[data-e-id='egrid-people'] tbody [data-e-select]");

        await boxes.Nth(0).ClickAsync();
        await boxes.Nth(1).ClickAsync();
        await boxes.Nth(2).ClickAsync();
        release.SetResult();

        await Assertions.Expect(page.Locator("[data-e-toast]").Filter(new() { HasText = "3 selected" })).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(2);
    }
}
