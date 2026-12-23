namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class CompositeRoleTests(SampleServer server)
{
    private const string Composite = "[role=grid], [role=tree], [role=treeitem], [role=menu], [role=menuitem], [role=tablist], [role=tab], [role=tabpanel]";

    private async Task<IPage> OpenWithoutScriptAsync(string path)
    {
        var context = await server.NewContextAsync(new() { JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync(path);
        return page;
    }

    [Theory]
    [InlineData("/probe/grid")]
    [InlineData("/probe/tree")]
    [InlineData("/probe/overlays")]
    [InlineData("/components/tabs")]
    public async Task Without_the_runtime_no_composite_role_promises_a_keyboard_model(string path)
    {
        var page = await OpenWithoutScriptAsync(path);

        await Assertions.Expect(page.Locator(Composite)).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("/probe/grid", "[role=grid]")]
    [InlineData("/probe/tree", "[role=tree] [role=treeitem]")]
    [InlineData("/probe/overlays", "[role=menu] [role=menuitem]")]
    [InlineData("/components/tabs", "[role=tablist] [role=tab]")]
    public async Task The_runtime_adds_the_roles(string path, string selector)
    {
        var page = await server.OpenAsync(path);

        await Assertions.Expect(page.Locator(selector).First).ToBeAttachedAsync();
    }

    [Fact]
    public async Task A_grid_row_and_cell_say_what_can_be_selected_and_edited()
    {
        var page = await server.OpenAsync("/probe/grid");
        var grid = page.Locator("table[role=grid]").First;

        await Assertions.Expect(grid).ToHaveAttributeAsync("aria-multiselectable", "true");
        await Assertions.Expect(grid.Locator("tbody tr[aria-selected=false]").First).ToBeAttachedAsync();
        await Assertions.Expect(grid.Locator("tbody [tabindex='0']")).ToHaveCountAsync(1);

        await page.GotoReadyAsync("/probe/grid-lab");
        var mixed = page.Locator("table[role=grid]:has(td[data-e-col=Id])").First;

        await Assertions.Expect(mixed.Locator("tbody td[data-e-col=Id]").First).ToHaveAttributeAsync("aria-readonly", "true");
        await Assertions.Expect(mixed.Locator("tbody td[data-e-editable][aria-readonly]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_chips_remove_button_is_at_least_24_pixels_in_every_theme()
    {
        foreach (var theme in EmblazorThemes.All)
        {
            await using var context = await server.NewContextAsync(new());
            var page = await context.NewPageAsync();
            await page.GotoReadyAsync($"/gallery/preferences?theme={theme.Name}&mode=light&returnUrl=%2Fprobe%2Foverlays");

            var box = (await page.Locator("[data-e-chip-remove]").First.BoundingBoxAsync())!;

            Assert.True(box.Width >= 24 && box.Height >= 24, $"{theme.Name}: {box.Width} by {box.Height}");
        }
    }
}
