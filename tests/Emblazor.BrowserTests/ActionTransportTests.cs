using System.Text.Json;

namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class ActionTransportTests(SampleServer server)
{
    private static Task<JsonElement> SendAsync(IPage page, string options) => page.EvaluateAsync<JsonElement>($$"""
        async () => {
            const { sendAction } = await import('/_content/Emblazor/core/action.js');
            return sendAction(document.getElementById('ebutton-hello-form'), {}, {{options}});
        }
        """);

    [Fact]
    public async Task An_action_with_a_timeout_fails_when_the_server_does_not_answer()
    {
        var page = await server.OpenAsync("/probe");
        await page.RouteAsync("**/probe", route => route.Request.Method == "POST" ? Task.CompletedTask : route.ContinueAsync());

        var result = await SendAsync(page, "{ timeout: 200, quiet: true }");

        Assert.False(result.GetProperty("ok").GetBoolean());
        Assert.True(result.GetProperty("failed").GetBoolean());
    }

    [Fact]
    public async Task An_expired_token_is_replaced_and_the_action_sent_again()
    {
        var page = await server.OpenAsync("/probe");
        await Stale(page);

        await page.GetByRole(AriaRole.Button, new() { Name = "Say hello" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Hello from the server");
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task A_token_that_cannot_be_replaced_is_reported()
    {
        var page = await server.OpenAsync("/probe");
        await Stale(page);
        await page.RouteAsync("**/probe", route => route.Request.Method == "GET" ? route.FulfillAsync(new() { Status = 500 }) : route.ContinueAsync());

        await page.GetByRole(AriaRole.Button, new() { Name = "Say hello" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast][data-level=error]")).ToContainTextAsync("antiforgery");
    }

    [Fact]
    public async Task A_hung_action_times_out_and_releases_its_button()
    {
        var page = await server.OpenPausedAsync("/probe");
        await page.RouteAsync("**/probe", route => route.Request.Method == "POST" ? Task.CompletedTask : route.ContinueAsync());
        var button = page.GetByRole(AriaRole.Button, new() { Name = "Say hello" });
        await button.ClickAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("data-pending", "");

        await page.Clock.RunForAsync(61_000);

        await Assertions.Expect(button).Not.ToHaveAttributeAsync("data-pending", "");
        await Assertions.Expect(page.Locator("[data-e-toast][data-level=error]")).ToContainTextAsync("couldn't be reached");
    }

    private static Task Stale(IPage page) =>
        page.EvaluateAsync("() => { document.querySelector('#ebutton-hello-form [name=__RequestVerificationToken]').value = 'stale'; }");

    [Fact]
    public async Task A_caller_can_keep_the_page_when_the_server_redirects()
    {
        var page = await server.OpenAsync("/probe/expired-sign-in");

        var result = await page.EvaluateAsync<JsonElement>("""
            async () => {
                const { sendAction } = await import('/_content/Emblazor/core/action.js');
                return sendAction(document.querySelector('form[data-e-form]'), {}, { quiet: true, followRedirect: false });
            }
            """);

        Assert.Equal("redirected", result.GetProperty("code").GetString());
        Assert.EndsWith("/probe/expired-sign-in", page.Url);
    }

    [Fact]
    public async Task A_redirect_to_a_script_url_is_not_followed()
    {
        var page = await server.OpenAsync("/probe/redirect");

        var response = await page.RunAndWaitForResponseAsync(
            () => page.GetByRole(AriaRole.Button, new() { Name = "Redirect to a script" }).ClickAsync(),
            r => r.Request.Method == "POST");
        await response.FinishedAsync();
        await page.SettleAsync();

        Assert.Contains("javascript:", await response.TextAsync());
        Assert.False(await page.EvaluateAsync<bool>("() => window.scriptRan === true"));
        Assert.EndsWith("/probe/redirect", page.Url);
    }

    [Fact]
    public async Task The_toast_cookie_is_deleted_under_a_path_base()
    {
        var page = await server.OpenAsync("/base/probe");

        var left = await page.EvaluateAsync<string>("""
            async () => {
                document.cookie = `emblazor-toasts=${encodeURIComponent('[{"message":"Carried","level":"info"}]')}; Path=/base`;
                const { initToasts } = await import('/_content/Emblazor/core/toast.js');
                initToasts();
                return document.cookie;
            }
            """);

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Carried");
        Assert.DoesNotContain("emblazor-toasts", left);
    }

    [Fact]
    public async Task A_sign_in_redirect_leaves_nothing_looking_saved()
    {
        var page = await server.OpenAsync("/probe/expired-sign-in");
        // Holds the page the runtime goes to, so what this one shows after the answer can be looked at.
        await page.RouteAsync("**/probe", route => Task.CompletedTask);
        var toggle = page.GetByRole(AriaRole.Switch, new() { Name = "Active" });
        var remove = page.Locator("[data-e-chip-remove]");

        await page.RunAndWaitForResponseAsync(() => toggle.ClickAsync(), r => r.Request.Method == "POST");
        await Assertions.Expect(toggle).Not.ToBeCheckedAsync();
        await page.RunAndWaitForResponseAsync(() => remove.ClickAsync(), r => r.Request.Method == "POST");

        await Assertions.Expect(page.Locator("[data-e-chip]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("[data-state=saved]")).ToHaveCountAsync(0);
    }
}
