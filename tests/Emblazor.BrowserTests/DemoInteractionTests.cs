namespace Emblazor.BrowserTests;

/// <summary>What happens when a visitor uses the demos the way they invite to be used.</summary>
[Collection(nameof(SampleServer))]
public sealed class DemoInteractionTests(SampleServer server)
{
    [Fact(Skip = DemoRoutes.Issue + "137")]
    public async Task The_link_among_the_button_sizes_stays_on_the_page()
    {
        var page = await server.OpenAsync("/components/button");

        await page.Locator("#sizes").GetByRole(AriaRole.Link, new() { Name = "A link" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Equal("/components/button", new Uri(page.Url).AbsolutePath);
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 137, new[] { "/components/breadcrumbs", "/components/nav-menu" }, MemberType = typeof(DemoRoutes))]
    public async Task A_demos_links_lead_to_pages_that_have_the_gallerys_navigation(string route)
    {
        var page = await server.OpenAsync(route);
        var links = await page.EvaluateAsync<string[]>("""
            () => [...new Set([...document.querySelectorAll('.demo-section__preview a[href], .sink-tile a[href]')]
                .map(link => new URL(link.href)).filter(url => url.origin === location.origin && url.pathname !== location.pathname).map(url => url.pathname))]
            """);

        var stranded = new List<string>();
        foreach (var link in links)
        {
            var response = await page.GotoAsync(link);
            if (!response!.Ok || await page.Locator(".gallery-header").CountAsync() == 0)
            {
                stranded.Add($"{link} ({response.Status})");
            }
        }

        Assert.Empty(stranded);
    }

    [Theory(Skip = DemoRoutes.Issue + "134")]
    [InlineData("Not yet")]
    [InlineData("Publish")]
    public async Task Either_footer_button_closes_the_publish_dialog(string button)
    {
        var page = await server.OpenAsync("/components/dialog");
        await page.GetByRole(AriaRole.Button, new() { Name = "Publish release" }).ClickAsync();
        var dialog = page.Locator("dialog#edialog-publish");
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await dialog.GetByRole(AriaRole.Button, new() { Name = button, Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToBeVisibleAsync();
        await Assertions.Expect(dialog).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Reloading_with_the_dialog_open_shows_the_dialog()
    {
        var page = await server.OpenAsync("/components/dialog");

        await page.GetByRole(AriaRole.Link, new() { Name = "Reload with the dialog open" }).ClickAsync();

        await Assertions.Expect(page.Locator("dialog#edialog-welcome")).ToBeVisibleAsync();
    }

    [Fact(Skip = DemoRoutes.Issue + "135")]
    public async Task Reloading_with_the_dialog_open_shows_it_again_after_it_was_closed()
    {
        var page = await server.OpenAsync("/components/dialog?welcome=1");
        var dialog = page.Locator("dialog#edialog-welcome");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        await Assertions.Expect(dialog).ToBeHiddenAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Reload with the dialog open" }).ClickAsync();

        await Assertions.Expect(dialog).ToBeVisibleAsync();
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.WithSidebarSkipping), 138, new[]
    {
        "/components", "/components/accordion", "/components/alert", "/components/app-shell",
        "/components/badge", "/components/breadcrumbs", "/components/button", "/components/card",
        "/components/dialog", "/components/menu", "/components/nav-menu", "/components/pagination",
        "/components/presentation", "/components/progress", "/components/select", "/components/spinner",
        "/components/stepper", "/components/tabs", "/components/text-field", "/components/toast",
        "/components/tooltip",
    }, MemberType = typeof(DemoRoutes))]
    public async Task The_sidebar_shows_the_link_of_the_page_it_is_on(string route)
    {
        var page = await server.OpenAsync(route);

        await Assertions.Expect(page.Locator(".gallery-nav__link[aria-current=page]")).ToBeInViewportAsync(new() { Ratio = 1 });
    }

    // Buttons that show a variant, size or tooltip placement and say so; Export CSV downloads, which the page doesn't
    // see, and Apply filters is out of sight until JavaScript is off.
    private static readonly HashSet<string> LooksOnly =
    [
        "Primary", "Secondary", "Outline", "Danger", "Ghost", "Link", "Small", "Medium", "Large", "Top", "Bottom", "Start", "End", "⌘",
        "Export CSV", "Apply filters",
    ];

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 144, new[] { "/components", "/components/card", "/components/tooltip" }, MemberType = typeof(DemoRoutes))]
    public async Task Every_button_in_a_demo_does_something(string route)
    {
        const string Buttons = ".demo-section__preview button:not(:disabled), .sink-tile button:not(:disabled)";
        var page = await server.OpenAsync(route);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var labels = await page.EvaluateAsync<string[]>("""
            selector => [...document.querySelectorAll(selector)].map(button =>
                button.checkVisibility({ visibilityProperty: true }) && !button.closest('[data-e=spreadsheet], [data-e=document-editor], [data-e=presentation]')
                    ? button.textContent.trim() || button.ariaLabel || '(unnamed)' : '')
            """, Buttons);

        var inert = new List<string>();
        var requests = 0;
        page.Request += (_, _) => requests++;
        for (var i = 0; i < labels.Length; i++)
        {
            if (labels[i].Length == 0 || LooksOnly.Contains(labels[i]) || labels[..i].Contains(labels[i]))
            {
                continue;
            }

            await page.GotoReadyAsync(route);
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            requests = 0;
            var changed = await page.EvaluateAsync<bool>("""
                async ([selector, index]) => {
                    const button = document.querySelectorAll(selector)[index];
                    let changed = false;
                    new MutationObserver(() => changed = true).observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true });
                    for (const type of ['toggle', 'invalid', 'focusin']) {
                        document.addEventListener(type, event => changed ||= event.target !== button, true);
                    }
                    button.click();
                    await new Promise(done => setTimeout(done, 150));
                    return changed;
                }
                """, new object[] { Buttons, i });
            if (!changed && requests == 0)
            {
                inert.Add(labels[i]);
            }
        }

        Assert.Empty(inert);
    }
}
