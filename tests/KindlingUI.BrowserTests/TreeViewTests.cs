namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class TreeViewTests(SampleServer server)
{
    private const string Tree = "[data-k-id='ktree-org']";

    private static ILocator Item(IPage page, string key) => page.Locator($"{Tree} li[data-k-key='{key}']");

    private static Task<string?> FocusedKey(IPage page) =>
        page.EvaluateAsync<string?>("() => document.activeElement?.getAttribute('data-k-key') ?? null");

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
        await Assertions.Expect(design.Locator("[data-k-placeholder]")).ToHaveCountAsync(0);
        Assert.False(await design.EvaluateAsync<bool>("item => item.hasAttribute('data-k-lazy')"));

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
        await Assertions.Expect(sales.Locator("summary input[data-k-select]")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync("Selected: dept:Sales");
        Assert.Equal("dept:Sales", await FocusedKey(page));
        Assert.Empty(server.ErrorsOn(page));
    }
}
