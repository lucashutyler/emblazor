namespace Emblazor.BrowserTests;

public static class PageExtensions
{
    /// <summary>Goes to a page and waits for the runtime to have set up its components, so input isn't lost.</summary>
    public static async Task GotoReadyAsync(this IPage page, string url)
    {
        await page.GotoAsync(url);
        await page.WaitForFunctionAsync("() => globalThis.__emblazor !== undefined");
        await page.EvaluateAsync("() => globalThis.__emblazor.ready()");
    }

    /// <summary>Goes to a URL with Blazor's enhanced navigation and waits for the runtime to have caught up.</summary>
    public static async Task EnhancedNavigateAsync(this IPage page, string url)
    {
        await page.EvaluateAsync("""
            url => new Promise(done => {
                const loaded = () => {
                    Blazor.removeEventListener('enhancedload', loaded);
                    done();
                };
                Blazor.addEventListener('enhancedload', loaded);
                Blazor.navigateTo(url);
            })
            """, url);
        await page.EvaluateAsync("() => globalThis.__emblazor.ready()");
    }

    /// <summary>Lets the page finish what it has already queued, and hand over what it has logged.</summary>
    public static Task SettleAsync(this IPage page) => page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => setTimeout(done)))");

    /// <summary>
    /// Keeps the server from seeing posts to <paramref name="url"/> until the returned source is completed, so a test can
    /// look at the page while it waits for an answer.
    /// </summary>
    public static async Task<TaskCompletionSource> HoldPostsAsync(this IPage page, string url)
    {
        var release = new TaskCompletionSource();
        await page.RouteAsync(url, async route =>
        {
            if (route.Request.Method == "POST")
            {
                await release.Task;
            }

            await route.ContinueAsync();
        });
        return release;
    }
}
