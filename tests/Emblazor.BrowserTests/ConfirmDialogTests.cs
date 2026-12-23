namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class ConfirmDialogTests(SampleServer server)
{
    private async Task<IPage> ChooseAsync(string item, string menu = "File")
    {
        var page = await server.OpenAsync("/probe/overlays");
        await page.GetByRole(AriaRole.Button, new() { Name = menu, Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = item, Exact = true }).ClickAsync();
        return page;
    }

    [Fact]
    public async Task The_question_is_the_dialogs_name_and_description()
    {
        var page = await ChooseAsync("Delete");

        var dialog = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Delete the file?" });

        await Assertions.Expect(dialog).ToHaveAccessibleDescriptionAsync("Delete the file?");
    }

    [Fact]
    public async Task Pressing_enter_again_does_not_confirm_a_destructive_action()
    {
        var page = await ChooseAsync("Delete");
        var dialog = page.GetByRole(AriaRole.Alertdialog);
        await Assertions.Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_harmless_confirmation_focuses_its_confirm_button()
    {
        var page = await ChooseAsync("Publish", "Release");

        await Assertions.Expect(page.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Confirm" })).ToBeFocusedAsync();
    }
}
