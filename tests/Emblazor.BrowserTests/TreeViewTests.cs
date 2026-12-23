namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class TreeViewTests(SampleServer server)
{
    private const string Tree = "[data-e-id='etree-org']";

    private static ILocator Item(IPage page, string key) => page.Locator($"{Tree} li[data-e-key='{key}']");

    private static Task<string?> FocusedKey(IPage page) =>
        page.EvaluateAsync<string?>("() => document.activeElement?.getAttribute('data-e-key') ?? null");

    [Fact]
    public async Task Arrow_keys_Home_End_and_typeahead_move_focus_between_nodes()
    {
        var page = await server.OpenAsync("/probe/tree");

        var tabStops = page.Locator($"{Tree} [role=treeitem][tabindex='0']");
        await Assertions.Expect(tabStops).ToHaveCountAsync(1);
        await tabStops.FocusAsync();
        Assert.Equal("dept:Engineering", await FocusedKey(page));

        await page.Keyboard.PressAsync("ArrowDown");
        Assert.Equal("dept:Design", await FocusedKey(page));
        await page.Keyboard.PressAsync("End");
        Assert.Equal("dept:PeopleOps", await FocusedKey(page));
        await page.Keyboard.PressAsync("Home");
        Assert.Equal("dept:Engineering", await FocusedKey(page));
        await page.Keyboard.PressAsync("s");
        Assert.Equal("dept:Sales", await FocusedKey(page));
        await page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal("dept:Design", await FocusedKey(page));
        await Assertions.Expect(tabStops).ToHaveCountAsync(1);
        await Assertions.Expect(Item(page, "dept:Design")).ToHaveAttributeAsync("tabindex", "0");
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task ArrowRight_loads_children_from_the_server_then_moves_into_them()
    {
        var page = await server.OpenAsync("/probe/tree");
        var design = Item(page, "dept:Design");

        await design.FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");

        await Assertions.Expect(design).ToHaveAttributeAsync("aria-expanded", "true");
        var children = design.Locator("[role=group] > [role=treeitem][aria-level='2']");
        await Assertions.Expect(children.First).ToBeVisibleAsync();
        await Assertions.Expect(design.Locator("[data-e-placeholder]")).ToHaveCountAsync(0);
        Assert.False(await design.EvaluateAsync<bool>("item => item.hasAttribute('data-e-lazy')"));

        await page.Keyboard.PressAsync("ArrowRight");
        Assert.StartsWith("person:", await FocusedKey(page));
        await page.Keyboard.PressAsync("ArrowLeft");
        Assert.Equal("dept:Design", await FocusedKey(page));
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(design).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(children.First).ToBeHiddenAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Space_selects_the_focused_node_and_reports_the_selection()
    {
        var page = await server.OpenAsync("/probe/tree");
        var sales = Item(page, "dept:Sales");

        await sales.FocusAsync();
        await page.Keyboard.PressAsync(" ");

        await Assertions.Expect(sales).ToHaveAttributeAsync("aria-selected", "true");
        await Assertions.Expect(sales.Locator(":scope > input[data-e-select]")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Selected: dept:Sales");
        Assert.Equal("dept:Sales", await FocusedKey(page));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Clicking_a_selectable_branchs_text_selects_it_and_leaves_it_closed()
    {
        var page = await server.OpenAsync("/probe/tree");
        var sales = Item(page, "dept:Sales");

        await sales.Locator(":scope > details > summary [data-e-label]").ClickAsync();

        await Assertions.Expect(sales.Locator(":scope > input[data-e-select]")).ToBeCheckedAsync();
        await Assertions.Expect(sales).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Empty(server.ErrorsOn(page));
    }

    [Theory]
    [InlineData("default")]
    [InlineData("bootstrap")]
    [InlineData("tailwind")]
    [InlineData("shadcn")]
    public async Task The_checkbox_sits_in_its_row_in_front_of_the_label(string theme)
    {
        await using var context = await server.NewContextAsync(new());
        var page = await context.NewPageAsync();
        await page.GotoReadyAsync($"/gallery/preferences?theme={theme}&mode=light&returnUrl=%2Fprobe%2Ftree");
        var sales = page.Locator("[data-e=tree][data-e-selection] [data-e-key='dept:Sales']").First;
        var text = sales.Locator(":scope > details > summary [data-e-label]");

        var box = (await sales.Locator(":scope > input[data-e-select]").BoundingBoxAsync())!;
        var row = (await sales.Locator(":scope > details > summary").BoundingBoxAsync())!;
        var label = (await text.BoundingBoxAsync())!;

        Assert.InRange(box.Y + box.Height / 2 - (row.Y + row.Height / 2), -2, 2);
        Assert.InRange(label.X - (box.X + box.Width), 4, 12);
    }
}
