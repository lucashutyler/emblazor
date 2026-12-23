namespace Emblazor.BrowserTests;

/// <summary>What only a browser shows: saves from typing, a card that is one big link, focus coming back and states the runtime sets.</summary>
[Collection(nameof(SampleServer))]
public sealed class ComponentBehaviorTests(SampleServer server)
{
    [Theory]
    [InlineData("input[name=motto]", "Onward", "Motto Onward.")]
    [InlineData("input[name='Person.Salary']", "72000", "Saved Person.Salary: 72000.")]
    [InlineData("input[name=hired]", "2025-05-06", "Saved hired:")]
    [InlineData("input[name=reviewed]", "2026-03-04T16:30", "Reviewed 2026-03-04T16:30.")]
    [InlineData("input[name=shift]", "07:45", "Shift 07:45.")]
    public async Task Leaving_a_changed_standalone_field_saves_it(string selector, string value, string message)
    {
        var page = await server.OpenAsync("/probe/inputs");
        var field = page.Locator(selector);

        await field.FillAsync(value);
        await field.BlurAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync(message);
    }

    [Fact]
    public async Task Clicking_anywhere_on_a_linked_card_follows_it()
    {
        var page = await server.OpenAsync("/components/card");

        await page.GetByText("Server actions, confirmation and pending states.", new() { Exact = true }).ClickAsync(new() { Force = true });

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/components/button$"));
    }

    [Fact]
    public async Task Closing_a_dialog_returns_focus_to_what_opened_it()
    {
        var page = await server.OpenAsync("/components/dialog");
        var opener = page.GetByRole(AriaRole.Button, new() { Name = "Read the terms" });
        await opener.FocusAsync();
        await opener.PressAsync("Enter");
        await Assertions.Expect(page.Locator("dialog[open]")).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(opener).ToBeFocusedAsync();
    }

    [Fact]
    public async Task A_cell_being_saved_is_pending_and_a_refused_one_is_invalid()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = page.Locator("[data-e-id='egrid-people'] tr[data-e-key='11'] td[data-e-col='Name']");
        var release = await page.HoldPostsAsync("**/probe/grid");

        await cell.DblClickAsync();
        await cell.Locator("input").FillAsync("a bad name");
        await cell.Locator("input").PressAsync("Enter");
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-state", "pending");
        release.SetResult();

        await Assertions.Expect(cell).ToHaveAttributeAsync("data-invalid", "");
    }

    [Fact]
    public async Task A_drop_zone_shows_files_being_dragged_over_it()
    {
        var page = await server.OpenAsync("/probe/upload");
        var zone = page.Locator("[data-e-dropzone]").First;

        await zone.EvaluateAsync("""
            zone => {
                const data = new DataTransfer();
                data.items.add(new File(['x'], 'a.txt'));
                zone.dispatchEvent(new DragEvent('dragover', { dataTransfer: data, bubbles: true, cancelable: true }));
            }
            """);

        await Assertions.Expect(zone).ToHaveAttributeAsync("data-state", "dragover");
    }

    [Fact]
    public async Task A_tree_item_waiting_for_its_children_is_loading()
    {
        var page = await server.OpenAsync("/probe/tree");
        var item = page.Locator("[role=treeitem][data-e-lazy]").First;
        var key = await item.GetAttributeAsync("data-e-key");
        var same = page.Locator($"[role=treeitem][data-e-key='{key}']").First;
        var release = await page.HoldPostsAsync("**/probe/tree**");

        await item.FocusAsync();
        await item.PressAsync("ArrowRight");
        await Assertions.Expect(same).ToHaveAttributeAsync("data-state", "loading");
        release.SetResult();

        await Assertions.Expect(same).Not.ToHaveAttributeAsync("data-state", "loading");
    }
}
