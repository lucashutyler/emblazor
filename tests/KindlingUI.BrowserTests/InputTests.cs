namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class InputTests(SampleServer server)
{
    private static ILocator FieldOf(IPage page, string control) => page.Locator($"[data-k-field]:has({control})");

    [Fact]
    public async Task Toggling_a_standalone_switch_saves_it_on_the_server()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var toggle = page.Locator("input[name=active][role=switch]");
        var wasOn = await toggle.IsCheckedAsync();

        await page.Locator($"label[for='{await toggle.GetAttributeAsync("id")}']").ClickAsync();

        await Assertions.Expect(FieldOf(page, "input[name=active]")).ToHaveAttributeAsync("data-state", "saved");
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync($"Saved active: {!wasOn}.");
        var reloaded = await server.OpenAsync("/probe/inputs");
        Assert.Equal(!wasOn, await reloaded.Locator("input[name=active][role=switch]").IsCheckedAsync());
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Choosing_an_option_in_a_standalone_select_saves_it_on_the_server()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var select = page.Locator("select[name=department]");
        var choice = await select.InputValueAsync() == "Design" ? "Support" : "Design";

        await select.SelectOptionAsync(choice);

        await Assertions.Expect(FieldOf(page, "select[name=department]")).ToHaveAttributeAsync("data-state", "saved");
        var reloaded = await server.OpenAsync("/probe/inputs");
        await Assertions.Expect(reloaded.Locator("select[name=department]")).ToHaveValueAsync(choice);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_choice_the_server_rejects_shows_its_message_and_stays_selected()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var select = page.Locator("select[name=department]");

        await select.SelectOptionAsync("PeopleOps");

        var field = FieldOf(page, "select[name=department]");
        await Assertions.Expect(field.Locator("[data-k-error-for=department]")).ToHaveTextAsync("People Ops is full.");
        await Assertions.Expect(field).ToHaveAttributeAsync("data-invalid", "");
        await Assertions.Expect(select).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(select).ToHaveValueAsync("PeopleOps");
    }

    [Fact]
    public async Task Choosing_a_radio_in_a_standalone_group_saves_it_on_the_server()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var current = await page.Locator("input[name=team]:checked").GetAttributeAsync("value");
        var choice = current == "Sales" ? "Engineering" : "Sales";

        await page.Locator($"input[name=team][value={choice}]").CheckAsync();

        await Assertions.Expect(FieldOf(page, "input[name=team]")).ToHaveAttributeAsync("data-state", "saved");
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync($"Saved team: {choice}.");
        var reloaded = await server.OpenAsync("/probe/inputs");
        await Assertions.Expect(reloaded.Locator($"input[name=team][value={choice}]")).ToBeCheckedAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Submitting_a_form_with_an_unchecked_checkbox_binds_false()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var form = page.Locator("form[data-k=form]");

        await form.Locator("input[name='Input.Start']").FillAsync("2026-04-01");
        await form.Locator("select[name='Input.Size']").SelectOptionAsync("S");
        await form.Locator("input[name='Input.Newsletter'][type=checkbox]").UncheckAsync();
        await form.Locator("input[name='Input.Terms'][type=checkbox]").CheckAsync();
        await form.Locator("button[type=submit]").ClickAsync();

        await Assertions.Expect(form).ToHaveAttributeAsync("data-state", "submitted");
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync("newsletter False, terms True, mentor False");
        Assert.Empty(server.ErrorsOn(page));
    }
}
