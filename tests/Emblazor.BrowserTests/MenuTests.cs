namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class MenuTests(SampleServer server)
{
    private const string Menu = "[data-e=menu]:has([form='emenu-file-form'])";

    private static ILocator Trigger(IPage page) => page.Locator($"{Menu} [data-e-menu-trigger]");

    private static ILocator Content(IPage page) => page.Locator($"{Menu} [role=menu]");

    private static ILocator Item(IPage page, string text) => Content(page).GetByRole(AriaRole.Menuitem, new() { Name = text, Exact = true });

    [Fact]
    public async Task The_keyboard_opens_the_menu_and_moves_between_enabled_items()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await Assertions.Expect(Trigger(page)).ToHaveAttributeAsync("aria-expanded", "false");

        await Trigger(page).FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");

        await Assertions.Expect(Content(page)).ToBeVisibleAsync();
        await Assertions.Expect(Trigger(page)).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(Item(page, "Open probe")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(Item(page, "Archive")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(Item(page, "Delete")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await Assertions.Expect(Item(page, "Explode")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(Item(page, "Open probe")).ToBeFocusedAsync();
        await Assertions.Expect(Content(page).Locator("[role=menuitem][tabindex='0']")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task ArrowUp_on_the_trigger_opens_at_the_last_item()
    {
        var page = await server.OpenAsync("/probe/overlays");

        await Trigger(page).FocusAsync();
        await page.Keyboard.PressAsync("ArrowUp");

        await Assertions.Expect(Item(page, "Explode")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Typing_a_letter_jumps_to_the_next_item_that_starts_with_it()
    {
        var page = await server.OpenPausedAsync("/probe/overlays");
        await Trigger(page).ClickAsync();
        await Assertions.Expect(Item(page, "Open probe")).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("d");
        await Assertions.Expect(Item(page, "Duplicate")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("d");
        await Assertions.Expect(Item(page, "Delete")).ToBeFocusedAsync();
        await page.Clock.RunForAsync(700);
        await page.Keyboard.TypeAsync("ex");
        await Assertions.Expect(Item(page, "Explode")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Escape_closes_the_menu_and_returns_focus_to_the_trigger()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await Trigger(page).ClickAsync();
        await Assertions.Expect(Item(page, "Open probe")).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(Content(page)).ToBeHiddenAsync();
        await Assertions.Expect(Trigger(page)).ToBeFocusedAsync();
        await Assertions.Expect(Trigger(page)).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task Choosing_an_action_item_posts_it_in_the_background_and_shows_the_result()
    {
        var page = await server.OpenAsync("/probe/overlays");
        var url = page.Url;
        await Trigger(page).FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("ArrowDown");

        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Archived the file");
        await Assertions.Expect(Content(page)).ToBeHiddenAsync();
        await Assertions.Expect(Trigger(page)).ToBeFocusedAsync();
        Assert.Equal(url, page.Url);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_confirmed_item_asks_first()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await Trigger(page).ClickAsync();

        await Item(page, "Delete").ClickAsync();
        var dialog = page.Locator("dialog[data-e-confirm][open]");
        await Assertions.Expect(dialog).ToContainTextAsync("Delete the file?");
        await dialog.Locator("[data-e-slot=confirm]").ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Deleted the file");
    }

    [Fact]
    public async Task A_server_failure_shows_an_error()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await Trigger(page).ClickAsync();

        await Item(page, "Explode").ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=error]")).ToBeVisibleAsync();
        await Assertions.Expect(Trigger(page)).Not.ToHaveAttributeAsync("data-pending", "");
    }

    [Fact]
    public async Task Clicking_outside_closes_the_menu()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await Trigger(page).ClickAsync();
        await Assertions.Expect(Content(page)).ToBeVisibleAsync();

        await page.Mouse.ClickAsync(5, 400);

        await Assertions.Expect(Content(page)).ToBeHiddenAsync();
        await Assertions.Expect(Trigger(page)).ToHaveAttributeAsync("aria-expanded", "false");
    }
}
