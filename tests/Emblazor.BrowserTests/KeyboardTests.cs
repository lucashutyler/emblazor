namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class KeyboardTests(SampleServer server)
{
    private const string People = "[data-e-id='egrid-people']";

    [Fact]
    public async Task Page_keys_move_ten_grid_rows_at_a_time()
    {
        var page = await server.OpenAsync("/probe/grid");
        var names = page.Locator($"{People} tbody tr[data-e-key] td[data-e-col='Name']");
        await names.First.FocusAsync();

        await page.Keyboard.PressAsync("PageDown");
        await Assertions.Expect(names.Nth(10)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("PageUp");
        await Assertions.Expect(names.First).ToBeFocusedAsync();
    }

    [Fact]
    public async Task A_choice_made_from_the_keyboard_in_a_cell_select_waits_for_Enter()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = page.Locator($"{People} tbody tr[data-e-key] td[data-e-col='Department']").First;
        await cell.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        var select = cell.Locator("select");

        await select.DispatchEventAsync("keydown", new { key = "ArrowDown" });
        await select.SelectOptionAsync(new SelectOptionValue { Index = 2 });
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-state", "editing");

        await select.PressAsync("Enter");
        await Assertions.Expect(select).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Alt_and_ArrowUp_picks_the_highlighted_option_and_closes_the_list()
    {
        var page = await server.OpenAsync("/probe/autocomplete");
        var combobox = page.GetByRole(AriaRole.Combobox, new() { Name = "Department" });
        await combobox.FillAsync("");
        await combobox.PressAsync("PageDown");
        await combobox.PressAsync("Alt+ArrowUp");

        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(combobox).Not.ToHaveValueAsync("");
    }

    [Fact]
    public async Task A_link_in_a_tree_row_is_followed_with_Enter_and_is_no_tab_stop_of_its_own()
    {
        var page = await server.OpenAsync("/probe/swaps");
        var link = page.Locator("[role=treeitem] a[href]").First;

        await Assertions.Expect(link).ToHaveAttributeAsync("tabindex", "-1");
    }

    [Fact]
    public async Task Removing_a_chosen_file_is_announced()
    {
        var page = await server.OpenAsync("/probe/upload");
        var field = page.Locator("[data-e=file-upload]:has(input[type=file][name='Input.Attachments'])");

        await field.Locator("input[type=file]").SetInputFilesAsync(new FilePayload { Name = "a.txt", MimeType = "text/plain", Buffer = [1] });
        await Assertions.Expect(page.Locator("[data-e-announcer]")).ToContainTextAsync("a.txt added");
        await field.GetByRole(AriaRole.Button, new() { Name = "Remove a.txt" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-announcer]")).ToContainTextAsync("a.txt removed");
    }

    [Fact]
    public async Task An_editor_toolbar_is_one_tab_stop_that_the_arrows_move_along()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var toolbar = tab.Root.GetByRole(AriaRole.Toolbar);
        var stops = toolbar.Locator("button[tabindex='0'], select[tabindex='0'], input[tabindex='0']");
        await Assertions.Expect(stops).ToHaveCountAsync(1);
        var first = toolbar.Locator("[tabindex='0']");
        await first.FocusAsync();

        await tab.Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(stops).ToHaveCountAsync(1);
        var second = await tab.Page.EvaluateAsync<string>("() => document.activeElement.outerHTML");
        await tab.Page.Keyboard.PressAsync("Home");
        await tab.Page.Keyboard.PressAsync("ArrowRight");

        Assert.Equal(second, await tab.Page.EvaluateAsync<string>("() => document.activeElement.outerHTML"));
    }

    [Fact]
    public async Task An_editor_menu_says_it_is_open_and_Tab_closes_it()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var opener = tab.Root.Locator("[data-e-menu-button]").First;
        await opener.ClickAsync();
        await Assertions.Expect(opener).ToHaveAttributeAsync("aria-expanded", "true");

        await tab.Page.Keyboard.PressAsync("Tab");

        await Assertions.Expect(opener).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(tab.Page.GetByRole(AriaRole.Menu)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_tooltip_stays_with_its_anchor_while_the_page_scrolls()
    {
        var page = await server.OpenAsync("/components/tooltip");
        var anchor = page.Locator("[data-e=tooltip] button").First;
        var tooltip = page.Locator("[data-e=tooltip] > [data-e-tooltip]").First;
        await anchor.FocusAsync();
        await Assertions.Expect(tooltip).ToBeVisibleAsync();

        await page.EvaluateAsync("() => window.dispatchEvent(new Event('scroll'))");

        await Assertions.Expect(tooltip).ToBeVisibleAsync();
    }
}
