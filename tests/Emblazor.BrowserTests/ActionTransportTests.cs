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
        await page.EvaluateAsync("() => { document.querySelector('#ebutton-hello-form [name=__RequestVerificationToken]').value = 'stale'; }");

        var refused = await SendAsync(page, "{ quiet: true }");
        var recovered = await SendAsync(page, "{ quiet: true, recoverToken: true }");

        Assert.Equal("antiforgery", refused.GetProperty("code").GetString());
        Assert.True(recovered.GetProperty("ok").GetBoolean());
    }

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
}
