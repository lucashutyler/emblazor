namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class FeedbackTests(SampleServer server)
{
    [Fact]
    public async Task Focusing_the_anchor_shows_its_tooltip_and_Escape_hides_it()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var anchor = page.Locator("#copy");
        var tooltip = page.Locator("[role=tooltip]");
        await Assertions.Expect(tooltip).ToHaveAttributeAsync("popover", "manual");
        var id = await tooltip.GetAttributeAsync("id");
        await Assertions.Expect(anchor).ToHaveAttributeAsync("aria-describedby", id!);

        await anchor.FocusAsync();

        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Assertions.Expect(tooltip).ToHaveTextAsync("Copies the link");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(tooltip).ToBeHiddenAsync();
        await Assertions.Expect(anchor).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Hovering_the_anchor_shows_the_tooltip_until_the_pointer_leaves()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var tooltip = page.Locator("[role=tooltip]");

        await page.Locator("#copy").HoverAsync();
        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await page.Mouse.MoveAsync(5, 5);

        await Assertions.Expect(tooltip).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Long_tooltip_text_wraps_at_the_themes_maximum_width()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var tooltip = page.Locator("[role=tooltip]");
        await tooltip.EvaluateAsync("element => { element.textContent = 'A long explanation of the button. '.repeat(10); }");

        await page.Locator("#copy").HoverAsync();
        await Assertions.Expect(tooltip).ToBeVisibleAsync();

        Assert.True(await tooltip.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth"));
    }

    [Fact]
    public async Task The_alert_dismiss_button_appears_with_javascript_and_removes_the_alert()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var alert = page.Locator("[data-k=alert]");
        var dismiss = alert.GetByRole(AriaRole.Button, new() { Name = "Dismiss" });

        await Assertions.Expect(dismiss).ToBeVisibleAsync();
        await dismiss.ClickAsync();

        await Assertions.Expect(alert).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Removing_a_chip_hides_it_and_runs_OnRemove_on_the_server()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var chip = page.Locator("[data-k-chip]", new() { HasText = "Design" });

        await chip.GetByRole(AriaRole.Button, new() { Name = "Remove Design" }).ClickAsync();

        await Assertions.Expect(chip).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync("Removed Design");
    }

    [Fact]
    public async Task A_chip_comes_back_when_the_server_fails_to_remove_it()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var chip = page.Locator("[data-k-chip]", new() { HasText = "Broken" });

        await chip.GetByRole(AriaRole.Button, new() { Name = "Remove Broken" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-k-toast][data-level=error]")).ToBeVisibleAsync();
        await Assertions.Expect(chip).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_client_only_chip_is_removed_without_a_request()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var chip = page.Locator("[data-k-chip]", new() { HasText = "Local" });
        var requests = 0;
        page.Request += (_, _) => requests++;

        await chip.GetByRole(AriaRole.Button, new() { Name = "Remove Local" }).ClickAsync();

        await Assertions.Expect(chip).ToHaveCountAsync(0);
        Assert.Equal(0, requests);
    }
}
