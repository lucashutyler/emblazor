namespace Emblazor.BrowserTests;

/// <summary>What a visitor meets on every page of the gallery, whichever component it shows.</summary>
[Collection(nameof(SampleServer))]
public sealed class DemoPageTests(SampleServer server)
{
    private const string WatchLoading = """
        window.scrolls = [];
        window.shifts = [];
        addEventListener('scroll', () => scrolls.push(Math.round(scrollY)));
        if (PerformanceObserver.supportedEntryTypes.includes('layout-shift')) {
            new PerformanceObserver(list => {
                for (const entry of list.getEntries()) {
                    shifts.push({ value: entry.value, sources: entry.sources.map(({ node, previousRect, currentRect }) => {
                        const element = node?.nodeType === Node.TEXT_NODE ? node.parentElement : node;
                        const name = element ? `${element.localName}#${element.id}.${element.className}` : '(gone)';
                        return `${name} ${Math.round(previousRect.y)}+${Math.round(previousRect.height)} -> ${Math.round(currentRect.y)}+${Math.round(currentRect.height)}`;
                    }) });
                }
            }).observe({ type: 'layout-shift', buffered: true });
        }
        """;

    public static TheoryData<string, int> RoutesAtWidths() =>
        new(from route in DemoRoutes.All().Select(row => row.Data) from width in new[] { 375, 768, 1280 } select (route, width));

    private async Task<IPage> LoadWatchedAsync(string route)
    {
        var context = await server.NewContextAsync();
        await context.AddInitScriptAsync(WatchLoading);
        var page = await context.NewPageAsync();
        await page.GotoReadyAsync(route);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.SettleAsync();
        return page;
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 132, new[] { "/components", "/components/presentation" }, MemberType = typeof(DemoRoutes))]
    public async Task A_page_stays_at_the_top_while_it_loads(string route)
    {
        var page = await LoadWatchedAsync(route);

        Assert.Empty(await page.EvaluateAsync<int[]>("() => scrolls"));
        Assert.Equal(0, await page.EvaluateAsync<int>("() => Math.round(scrollY)"));
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 141, new[] { "/components", "/components/document-editor", "/components/presentation" }, MemberType = typeof(DemoRoutes))]
    public async Task A_page_doesnt_move_its_content_while_it_loads(string route)
    {
        TestBrowser.RequireChromium("Only Chromium reports layout shifts.");
        var page = await LoadWatchedAsync(route);

        Assert.Empty(await page.EvaluateAsync<string[]>("""
            () => shifts.filter(shift => shift.value >= 0.005).map(shift => `${shift.value.toFixed(3)}: ${shift.sources.join('; ')}`)
            """));
    }

    [Theory]
    [MemberData(nameof(RoutesAtWidths))]
    public async Task A_page_fits_the_width_of_the_window(string route, int width)
    {
        var page = await server.OpenAsync(route);
        await page.SetViewportSizeAsync(width, 800);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Empty(await page.EvaluateAsync<string[]>("""
            () => {
                const width = document.documentElement.clientWidth;
                if (document.documentElement.scrollWidth <= width) {
                    return [];
                }
                const wide = [...document.body.querySelectorAll('*')].filter(e => e.checkVisibility() && e.getBoundingClientRect().right > width + 1);
                return [`${document.documentElement.scrollWidth} > ${width}`, ...wide.slice(0, 5).map(e => `${e.localName}.${e.className}`)];
            }
            """));
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.All), MemberType = typeof(DemoRoutes))]
    public async Task Ids_are_unique(string route)
    {
        var page = await server.OpenAsync(route);

        Assert.Empty(await page.EvaluateAsync<string[]>("""
            () => {
                const ids = [...document.querySelectorAll('[id]')].map(element => element.id);
                return [...new Set(ids.filter((id, index) => ids.indexOf(id) !== index))];
            }
            """));
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 133, new[] { "/components", "/components/card", "/components/grid", "/components/menu" }, MemberType = typeof(DemoRoutes))]
    public async Task A_popover_is_in_place_as_soon_as_it_opens(string route)
    {
        var page = await server.OpenAsync(route);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Where a popover is right after the click is where the next frame would paint it.
        Assert.Empty(await page.EvaluateAsync<string[]>("""
            async () => {
                const moved = [];
                const where = element => { const { x, y } = element.getBoundingClientRect(); return `${Math.round(x)},${Math.round(y)}`; };
                for (const trigger of document.querySelectorAll('.gallery-main button[popovertarget]:not(:disabled)')) {
                    const popover = document.getElementById(trigger.getAttribute('popovertarget'));
                    if (!popover || !trigger.checkVisibility()) {
                        continue;
                    }
                    trigger.scrollIntoView({ block: 'center' });
                    trigger.click();
                    const first = where(popover);
                    await new Promise(done => requestAnimationFrame(() => setTimeout(() => requestAnimationFrame(done))));
                    const settled = where(popover);
                    if (first !== settled) {
                        moved.push(`${trigger.textContent.trim() || trigger.ariaLabel}: ${first} -> ${settled}`);
                    }
                    popover.hidePopover();
                }
                return moved;
            }
            """));
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 132, new[] { "/components", "/components/presentation" }, MemberType = typeof(DemoRoutes))]
    public async Task Following_a_link_to_a_page_starts_it_at_the_top(string route)
    {
        var page = await server.OpenAsync(route == "/components/grid" ? "/components/chart" : "/components/grid");
        await page.EvaluateAsync("() => scrollTo(0, 900)");

        await page.Locator($".gallery-header__links a[href='{route}'], .gallery-nav__link[href='{route}']").First.ClickAsync();
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == route);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.SettleAsync();

        Assert.Equal(0, await page.EvaluateAsync<int>("() => Math.round(scrollY)"));
        Assert.Empty(server.ErrorsOn(page));
    }

    /// <summary>For looking over the gallery by eye: writes a picture of every page in every theme to <c>EMBLAZOR_SCREENSHOT_DIR</c>.</summary>
    [Theory]
    [InlineData("default", "light")]
    [InlineData("default", "dark")]
    [InlineData("bootstrap", "light")]
    [InlineData("tailwind", "light")]
    [InlineData("shadcn", "dark")]
    public async Task Pictures_of_every_page(string theme, string mode)
    {
        var folder = Environment.GetEnvironmentVariable("EMBLAZOR_SCREENSHOT_DIR");
        Assert.SkipWhen(string.IsNullOrEmpty(folder), "Set EMBLAZOR_SCREENSHOT_DIR to take pictures.");
        var page = await server.OpenAsync($"/gallery/preferences?theme={theme}&mode={mode}");

        foreach (var route in DemoRoutes.All().Select(row => row.Data))
        {
            await page.GotoReadyAsync(route);
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            var name = route == "/" ? "home" : route.Trim('/').Replace('/', '-');
            await page.ScreenshotAsync(new() { Path = Path.Combine(folder!, $"{theme}-{mode}", $"{name}.png"), FullPage = true });
        }
    }
}
