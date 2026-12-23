namespace Emblazor.BrowserTests;

/// <summary>A modal dialog makes the rest of the page inert, toasts included unless they're inside it.</summary>
[Collection(nameof(SampleServer))]
public sealed class ModalToastTests(SampleServer server)
{
    private static ILocator Dialog(IPage page) => page.Locator("dialog[data-e=dialog]");

    private static async Task<IPage> FailInDialogAsync(SampleServer server)
    {
        var page = await server.OpenAsync("/probe/dialog-error");
        await page.GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync();
        await Dialog(page).GetByRole(AriaRole.Button, new() { Name = "Send" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToBeVisibleAsync();
        return page;
    }

    private static async Task<bool> ExposedAsync(IPage page, string text)
    {
        var session = await page.Context.NewCDPSessionAsync(page);
        var tree = await session.SendAsync("Accessibility.getFullAXTree");
        return tree!.Value.GetProperty("nodes").EnumerateArray().Any(node =>
            !node.GetProperty("ignored").GetBoolean()
            && node.TryGetProperty("name", out var name)
            && name.TryGetProperty("value", out var value)
            && value.ToString().Contains(text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_toast_over_a_modal_dialog_is_read_and_can_be_dismissed_without_closing_it()
    {
        var page = await FailInDialogAsync(server);

        // Only Chromium hands a test its accessibility tree. Elsewhere the click below still shows the toast isn't inert.
        if (TestBrowser.IsChromium)
        {
            Assert.True(await ExposedAsync(page, "Something went wrong on the server."));
        }

        await page.Locator("[data-e-toast] [data-e-dismiss]").ClickAsync(new() { Timeout = 3000 });

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(0);
        await Assertions.Expect(Dialog(page)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_toast_outlives_the_dialog_it_appeared_in()
    {
        var page = await FailInDialogAsync(server);

        await page.Keyboard.PressAsync("Escape");

        await Assertions.Expect(Dialog(page)).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToBeVisibleAsync();
        await page.Locator("[data-e-toast] [data-e-dismiss]").ClickAsync(new() { Timeout = 3000 });
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_toast_already_showing_can_be_dismissed_after_a_dialog_opens_over_it()
    {
        var page = await server.OpenAsync("/probe/dialog-error");
        await page.EvaluateAsync("async () => (await import('/_content/Emblazor/core/toast.js')).showToast({ message: 'Early', level: 'info' })");
        await page.GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync();

        await page.Locator("[data-e-toast] [data-e-dismiss]").ClickAsync(new() { Timeout = 3000 });

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(0);
        await Assertions.Expect(Dialog(page)).ToBeVisibleAsync();
    }
}
