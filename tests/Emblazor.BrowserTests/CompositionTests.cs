namespace Emblazor.BrowserTests;

/// <summary>The keys an input method takes while composing text, such as the Enter that accepts a word, aren't commands.</summary>
[Collection(nameof(SampleServer))]
public sealed class CompositionTests(SampleServer server)
{
    private static Task ComposingKeyAsync(ILocator target, string key) => target.EvaluateAsync(
        "(element, key) => element.dispatchEvent(new KeyboardEvent('keydown', { key, isComposing: true, bubbles: true, cancelable: true }))", key);

    [Fact]
    public async Task Enter_during_composition_does_not_choose_an_autocomplete_option()
    {
        var page = await server.OpenAsync("/probe/autocomplete");
        var combobox = page.GetByRole(AriaRole.Combobox, new() { Name = "Department" });
        await combobox.FillAsync("");
        await combobox.PressAsync("ArrowDown");
        await combobox.PressAsync("ArrowDown");

        await ComposingKeyAsync(combobox, "Enter");

        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(page.Locator("[data-e-value][name='Input.Department']")).Not.ToHaveValueAsync("Design");
    }

    [Fact]
    public async Task Enter_and_Escape_during_composition_leave_a_grid_editor_open()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = page.Locator("[data-e-id='egrid-people'] tr[data-e-key='6'] td[data-e-col='Name']");
        await cell.DblClickAsync();
        var editor = cell.Locator("input");
        await editor.FillAsync("Half a wo");

        await ComposingKeyAsync(editor, "Enter");
        await ComposingKeyAsync(editor, "Escape");

        await Assertions.Expect(editor).ToHaveValueAsync("Half a wo");
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-state", "editing");
    }

    [Fact]
    public async Task A_server_filter_waits_for_the_composition_to_end()
    {
        var page = await server.OpenAsync("/probe/grid");
        var queries = 0;
        page.Request += (_, request) => queries += request.Headers.ContainsKey("emblazor-region") ? 1 : 0;
        var filter = page.Locator("[data-e-id='egrid-paged'] [data-e-filter='Name']");

        await filter.EvaluateAsync("input => { input.value = 'a'; input.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true })); }");
        await page.WaitForTimeoutAsync(600);
        Assert.Equal(0, queries);
        await filter.EvaluateAsync("input => input.dispatchEvent(new CompositionEvent('compositionend', { bubbles: true }))");

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"paged\.q\.Name=a$"));
        Assert.Equal(1, queries);
    }
}
