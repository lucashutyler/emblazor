namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class AnnouncementTests(SampleServer server)
{
    private static ILocatorAssertions Announced(IPage page) => Assertions.Expect(page.Locator("[data-e-announcer]"));

    [Fact]
    public async Task A_saved_field_is_announced()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var select = page.Locator("select[name=department]");

        await select.SelectOptionAsync(await select.InputValueAsync() == "Design" ? "Support" : "Design");

        await Announced(page).ToHaveTextAsync("Saved");
    }

    [Fact]
    public async Task An_error_that_arrives_after_focus_has_moved_on_is_announced_with_the_fields_label()
    {
        var page = await server.OpenAsync("/probe/inputs");

        await page.Locator("select[name=department]").SelectOptionAsync("PeopleOps");

        await Announced(page).ToHaveTextAsync("Department: People Ops is full.");
    }

    [Fact]
    public async Task The_number_of_matching_options_is_announced()
    {
        var page = await server.OpenAsync("/probe/autocomplete");
        var combobox = page.GetByRole(AriaRole.Combobox, new() { Name = "Department" });

        await combobox.FillAsync("sup");
        await Announced(page).ToHaveTextAsync("1 result");
        await combobox.FillAsync("zzz");
        await Announced(page).ToHaveTextAsync("No matches");
        await combobox.FillAsync("e");
        await Announced(page).ToHaveTextAsync(new System.Text.RegularExpressions.Regex(@"^\d+ results$"));
    }

    [Fact]
    public async Task A_finished_upload_is_announced()
    {
        var page = await server.OpenAsync("/probe/upload");

        await page.Locator("input[type=file][name=docs]").SetInputFilesAsync(new FilePayload { Name = "notes.txt", MimeType = "text/plain", Buffer = "hello"u8.ToArray() });

        await Announced(page).ToHaveTextAsync("Upload complete");
    }

    [Fact]
    public async Task A_removed_row_is_announced()
    {
        var page = await server.OpenAsync("/probe/grid-lab");

        await page.Locator("[data-e-id='egrid-few'] tr[data-e-key='1'] [data-e-row-action='delete']").ClickAsync();

        await Announced(page).ToHaveTextAsync("Row removed");
    }

    [Fact]
    public async Task Lazily_loaded_children_are_announced()
    {
        var page = await server.OpenAsync("/probe/swaps");
        await page.Locator("[data-e-id='etree-lazy'] li[data-e-key='Guides']").FocusAsync();

        await page.Keyboard.PressAsync("ArrowRight");

        await Announced(page).ToHaveTextAsync("2 items loaded");
    }
}
