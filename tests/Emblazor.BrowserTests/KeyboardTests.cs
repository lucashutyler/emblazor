namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class KeyboardTests(SampleServer server)
{
    private static ILocator Combobox(IPage page) => page.GetByRole(AriaRole.Combobox, new() { Name = "Department" });

    private static ILocator DepartmentValue(IPage page) => page.Locator("[data-e-value][name='Input.Department']");

    [Fact]
    public async Task Space_follows_a_link_in_a_menu()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await page.Locator("[data-e=menu]:has([form='emenu-file-form']) [data-e-menu-trigger]").PressAsync("ArrowDown");
        await Assertions.Expect(page.GetByRole(AriaRole.Menuitem, new() { Name = "Open probe" })).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Space");

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/probe$"));
    }

    [Fact]
    public async Task Space_selects_the_focused_tab()
    {
        var page = await server.OpenAsync("/components/tabs");
        var billing = page.Locator("[data-e=tabs][data-e-query-key='tab'] [role=tab][data-e-tab='billing']");
        await billing.FocusAsync();

        await page.Keyboard.PressAsync("Space");

        await Assertions.Expect(billing).ToHaveAttributeAsync("aria-selected", "true");
    }

    [Fact]
    public async Task Enter_follows_a_link_inside_a_tree_node()
    {
        var page = await server.OpenAsync("/probe/swaps");
        await page.Locator("[data-e-id='etree-lazy'] li[data-e-key='Guides']").FocusAsync();

        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/probe/overlays$"));
    }

    [Fact]
    public async Task Tab_accepts_the_option_highlighted_with_the_keyboard()
    {
        var page = await server.OpenAsync("/probe/autocomplete");

        await Combobox(page).FillAsync("");
        await Combobox(page).PressAsync("ArrowDown");
        await Combobox(page).PressAsync("ArrowDown");
        await Combobox(page).PressAsync("Tab");

        await Assertions.Expect(Combobox(page)).ToHaveValueAsync("Design");
        await Assertions.Expect(DepartmentValue(page)).ToHaveValueAsync("Design");
        await Assertions.Expect(Combobox(page)).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task Removing_the_last_chip_moves_focus_on_rather_than_losing_it()
    {
        var page = await server.OpenAsync("/probe/overlays");

        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Local" }).PressAsync("Enter");
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Broken" }).FocusAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Design" }).PressAsync("Enter");

        await Assertions.Expect(page.Locator("[data-e-chip]", new() { HasText = "Design" })).ToHaveCountAsync(0);
        Assert.NotEqual("BODY", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
    }

    [Fact]
    public async Task Removing_a_chip_with_no_other_beside_it_moves_focus_to_what_follows()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await page.Locator("[data-e-chip]", new() { HasText = "Design" }).EvaluateAsync("chip => chip.remove()");
        await page.Locator("[data-e-chip]", new() { HasText = "Broken" }).EvaluateAsync("chip => chip.remove()");

        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Local" }).PressAsync("Enter");

        await Assertions.Expect(page.Locator("#copy")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Dismissing_an_alert_keeps_focus_on_the_page()
    {
        var page = await server.OpenAsync("/probe/overlays");

        await page.Locator("[data-e=alert] [data-e-dismiss]").PressAsync("Enter");

        await Assertions.Expect(page.Locator("[data-e=alert]")).ToHaveCountAsync(0);
        Assert.NotEqual("BODY", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
    }
}
