namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class ToastTests(SampleServer server)
{
    private static Task ShowAsync(IPage page, string message, string level) => page.EvaluateAsync(
        "async ([message, level]) => (await import('/_content/Emblazor/core/toast.js')).showToast({ message, level })",
        new[] { message, level });

    private static ILocator Toasts(IPage page) => page.Locator("[data-e-toasts] [data-e-toast]");

    [Fact]
    public async Task Toasts_stack_in_the_order_they_arrive()
    {
        var page = await server.OpenAsync("/probe/overlays");

        await ShowAsync(page, "First", "info");
        await ShowAsync(page, "Second", "success");

        await Assertions.Expect(Toasts(page)).ToContainTextAsync(["First", "Second"]);
        var first = await Toasts(page).First.BoundingBoxAsync();
        var second = await Toasts(page).Last.BoundingBoxAsync();
        Assert.True(first!.Y + first.Height <= second!.Y, "The toasts overlap.");
    }

    [Fact]
    public async Task A_toast_leaves_by_itself_unless_it_is_being_pointed_at()
    {
        var page = await server.OpenPausedAsync("/probe/overlays");
        await ShowAsync(page, "Saved", "success");
        await ShowAsync(page, "Kept", "success");
        await Toasts(page).Filter(new() { HasText = "Kept" }).HoverAsync();

        await page.Clock.RunForAsync(10_000);

        await Assertions.Expect(Toasts(page)).ToHaveCountAsync(1);
        await Assertions.Expect(Toasts(page)).ToContainTextAsync("Kept");
    }

    [Fact]
    public async Task Dismissing_the_focused_toast_leaves_focus_on_the_page()
    {
        var page = await server.OpenAsync("/probe/overlays");
        await ShowAsync(page, "Saved", "success");
        var dismiss = Toasts(page).Locator("[data-e-dismiss]");
        await dismiss.FocusAsync();

        await dismiss.PressAsync("Enter");

        await Assertions.Expect(Toasts(page)).ToHaveCountAsync(0);
        Assert.NotEqual("BODY", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
    }
}
