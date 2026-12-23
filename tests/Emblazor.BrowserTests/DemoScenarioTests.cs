using System.Text.RegularExpressions;
namespace Emblazor.BrowserTests;

/// <summary>Single demos, used as their descriptions say to.</summary>
[Collection(nameof(SampleServer))]
public sealed class DemoScenarioTests(SampleServer server)
{
    private static Task<int> ScrollAsync(IPage page) => page.EvaluateAsync<int>("() => Math.round(scrollY)");

    [Theory]
    [MemberData(nameof(DemoRoutes.All), MemberType = typeof(DemoRoutes))]
    public async Task A_page_doesnt_take_the_focus_as_it_loads(string route)
    {
        var page = await server.OpenAsync(route);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Equal("BODY", await page.EvaluateAsync<string>("() => document.activeElement.tagName"));
    }

    [Fact(Skip = DemoRoutes.Issue + "138")]
    public async Task The_sidebar_stays_in_view_while_the_page_scrolls()
    {
        var page = await server.OpenAsync("/components/grid");

        await page.EvaluateAsync("() => scrollTo(0, 3000)");

        await Assertions.Expect(page.Locator(".gallery-nav__link[aria-current=page]")).ToBeInViewportAsync();
    }

    [Theory]
    [InlineData("/components/pagination", "#window-and-query-key", "Next")]
    [InlineData("/components/pagination", "#paging-a-list", "Next")]
    [InlineData("/components/stepper", "#wizard", "Next")]
    [InlineData("/components/stepper", "#free-navigation", "Next")]
    [InlineData("/components/tabs", "#several-on-one-page", "Settings")]
    [InlineData("/components/grid", "#server-paging", "Next")]
    [InlineData("/components/grid", "#row-actions-and-selection", "Profile")]
    [InlineData("/components/grid", "#toolbar-export-and-column-tools", "Reload")]
    public async Task Using_a_demo_partway_down_the_page_keeps_it_in_view(string route, string section, string link)
    {
        var page = await server.OpenAsync(route);
        var demo = page.Locator($"{section} .demo-section__preview");
        await demo.EvaluateAsync("demo => scrollTo(0, demo.getBoundingClientRect().top + scrollY - 200)");

        var control = demo.GetByRole(AriaRole.Link, new() { Name = link }).Or(demo.GetByRole(AriaRole.Tab, new() { Name = link })).First;
        await control.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.SettleAsync();

        await Assertions.Expect(demo).ToBeInViewportAsync();
        Assert.InRange(await demo.EvaluateAsync<double>("demo => demo.getBoundingClientRect().top"), -300, 400);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Finishing_the_wizard_keeps_it_in_view()
    {
        var page = await server.OpenAsync("/components/stepper");
        var demo = page.Locator("#wizard .demo-section__preview");
        await demo.EvaluateAsync("demo => scrollTo(0, demo.getBoundingClientRect().top + scrollY - 100)");
        await demo.GetByRole(AriaRole.Link, new() { Name = "Next" }).ClickAsync();
        await Assertions.Expect(demo).ToContainTextAsync("Step 2 of 3");
        await demo.GetByRole(AriaRole.Link, new() { Name = "Next" }).ClickAsync();
        await Assertions.Expect(demo).ToContainTextAsync("Step 3 of 3");
        var before = await ScrollAsync(page);

        await demo.GetByRole(AriaRole.Link, new() { Name = "Finish" }).ClickAsync();

        await Assertions.Expect(demo).ToContainTextAsync("Step 1 of 3");
        Assert.Equal(before, await ScrollAsync(page));
    }

    [Theory(Skip = DemoRoutes.Issue + "140")]
    [InlineData("Theme", "Bootstrap")]
    [InlineData("Color mode", "Dark")]
    public async Task Switching_the_look_keeps_the_place_on_the_page(string switcher, string choice)
    {
        var page = await server.OpenAsync("/components/grid");
        await page.EvaluateAsync("() => scrollTo(0, 3000)");

        await page.GetByRole(AriaRole.Navigation, new() { Name = switcher }).GetByRole(AriaRole.Link, new() { Name = choice }).ClickAsync();
        await page.WaitForFunctionAsync("choice => document.documentElement.dataset.galleryTheme === choice || document.documentElement.dataset.eMode === choice", choice.ToLowerInvariant());
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.InRange(await ScrollAsync(page), 2000, 4000);
    }

    [Fact(Skip = DemoRoutes.Issue + "143")]
    public async Task Saving_the_nickname_updates_what_the_demo_says_the_server_has()
    {
        var page = await server.OpenAsync("/components/text-field");

        await page.GetByLabel("Nickname").FillAsync("flame");
        await page.GetByLabel("Nickname").BlurAsync();
        await Assertions.Expect(page.Locator("[data-e-field]:has([name=nickname])")).ToHaveAttributeAsync("data-state", "saved");

        await Assertions.Expect(page.Locator(".demo-output")).ToContainTextAsync("flame");
    }

    [Fact(Skip = DemoRoutes.Issue + "142")]
    public async Task Choosing_who_is_on_call_updates_the_on_call_column()
    {
        var page = await server.OpenAsync("/components/grid");
        var row = page.Locator("[data-e-id='egrid-actions'] tbody tr[data-e-key]").First;
        await Assertions.Expect(row.Locator("[data-e-col=OnCall]")).ToHaveTextAsync("No");

        await row.Locator("input[type=checkbox]").CheckAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("on call");

        await Assertions.Expect(row.Locator("[data-e-col=OnCall]")).ToHaveTextAsync("Yes");
    }

    [Fact]
    public async Task Removing_a_row_updates_the_row_count()
    {
        var page = await server.OpenAsync("/components/grid");
        var grid = page.Locator("[data-e-id='egrid-actions']");
        await Assertions.Expect(grid).ToContainTextAsync("10 rows");

        await grid.GetByRole(AriaRole.Button, new() { Name = "Remove" }).First.ClickAsync();
        await page.Locator("dialog[data-e-confirm][open] [data-e-slot=confirm]").ClickAsync();
        await Assertions.Expect(grid.Locator("tbody tr[data-e-key]")).ToHaveCountAsync(9);

        await Assertions.Expect(grid).ToContainTextAsync("9 rows");
    }

    [Fact(Skip = DemoRoutes.Issue + "139")]
    public async Task The_navigation_drawer_closes_after_a_link_in_it_is_followed()
    {
        var page = await server.OpenAsync("/components/button");
        await page.SetViewportSizeAsync(375, 800);
        await page.GetByRole(AriaRole.Button, new() { Name = "Components" }).ClickAsync();

        await page.Locator(".gallery-nav__link[href='/components/chip']").ClickAsync();
        await page.WaitForURLAsync("**/components/chip");
        await page.SettleAsync();

        await Assertions.Expect(page.Locator("#gallery-nav")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task The_million_rows_can_be_scrolled_to_the_end()
    {
        var page = await server.OpenAsync("/components/spreadsheet");
        var sheet = page.Locator("[data-e=spreadsheet]:has([aria-label='Ledger']), [data-e=spreadsheet][aria-label='Ledger']").First;
        await sheet.ScrollIntoViewIfNeededAsync();

        await sheet.EvaluateAsync("""
            sheet => {
                const scroller = [...sheet.querySelectorAll('*')].find(e => e.scrollHeight > e.clientHeight + 1000);
                scroller.scrollTop = scroller.scrollHeight;
            }
            """);

        await Assertions.Expect(sheet).ToContainTextAsync(new Regex("1,?000,?00[01]"));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task The_read_only_document_shows_its_text_once_it_is_scrolled_to()
    {
        var page = await server.OpenAsync("/components/document-editor");
        var section = page.Locator("#read-only");

        await section.ScrollIntoViewIfNeededAsync();

        await Assertions.Expect(section).ToContainTextAsync("Moving the help desk to one queue");
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 145, new[] { "/components/checkbox-and-switch", "/components/date-and-time-fields", "/components/number-field", "/components/radio-group", "/components/select", "/components/tree-view" }, MemberType = typeof(DemoRoutes))]
    public async Task The_classes_a_demo_adds_have_styles(string route)
    {
        var page = await server.OpenAsync(route);

        Assert.Empty(await page.EvaluateAsync<string[]>("""
            () => {
                const used = [...document.querySelectorAll('.demo-section__preview [class*=demo-]')].flatMap(e => [...e.classList]).filter(name => name.startsWith('demo-'));
                const rules = [...document.styleSheets].flatMap(sheet => [...sheet.cssRules]).map(rule => rule.cssText).join('\n');
                return [...new Set(used)].filter(name => !rules.includes(`.${name}`));
            }
            """));
    }

    [Theory]
    [InlineData("default", Skip = DemoRoutes.Issue + "146")]
    [InlineData("bootstrap")]
    [InlineData("tailwind", Skip = DemoRoutes.Issue + "146")]
    [InlineData("shadcn", Skip = DemoRoutes.Issue + "146")]
    public async Task Fields_side_by_side_line_up_and_their_adornments_are_as_tall_as_their_inputs(string theme)
    {
        var page = await server.OpenAsync($"/gallery/preferences?theme={theme}&returnUrl=%2Fcomponents%2Ftext-field");

        var tops = await page.Locator("#hints-adornments-and-states input[name=handle], #hints-adornments-and-states input[name=domain], #hints-adornments-and-states input[name=locked]")
            .EvaluateAllAsync<int[]>("inputs => inputs.map(input => Math.round(input.getBoundingClientRect().top))");
        Assert.Single(tops.Distinct());
        Assert.InRange(await page.Locator("input[name=domain]").EvaluateAsync<double>("input => Math.abs(input.parentElement.getBoundingClientRect().height - input.getBoundingClientRect().height)"), 0, 3);
    }

    [Theory(Skip = DemoRoutes.Issue + "147")]
    [InlineData("default")]
    [InlineData("bootstrap")]
    [InlineData("tailwind")]
    [InlineData("shadcn")]
    public async Task A_disabled_file_upload_looks_disabled(string theme)
    {
        var page = await server.OpenAsync($"/gallery/preferences?theme={theme}&returnUrl=%2Fcomponents%2Ffile-upload");
        const string Look = """
            input => {
                const field = input.closest('[data-e=file-upload]') ?? input.closest('[data-e-field]');
                const prompt = [...field.querySelectorAll('*')].filter(e => e.checkVisibility() && /drop them here/.test(e.textContent));
                return prompt.map(e => { const s = getComputedStyle(e); return [s.opacity, s.cursor, s.color, s.backgroundColor, s.borderColor].join(); }).join(' | ');
            }
            """;

        var enabled = await page.Locator("input[type=file][name=notes]").EvaluateAsync<string>(Look);
        var disabled = await page.Locator("input[type=file][name=locked]").EvaluateAsync<string>(Look);

        Assert.NotEmpty(enabled);
        Assert.NotEqual(enabled, disabled);
    }

    [Theory]
    [MemberData(nameof(DemoRoutes.Skipping), 150, new[] { "/components/chip", "/components/document-editor", "/components/file-upload", "/components/pagination", "/components/presentation" }, MemberType = typeof(DemoRoutes))]
    public async Task A_page_shows_display_names_and_csharp_type_names(string route)
    {
        var page = await server.OpenAsync(route);
        var text = await page.Locator("main").InnerTextAsync();

        Assert.DoesNotMatch(@"\bPeopleOps\b", text);
        Assert.DoesNotMatch(@"\bInt64\b", text);
    }

    [Fact(Skip = DemoRoutes.Issue + "148")]
    public async Task The_pie_is_drawn_as_large_as_the_donut_next_to_it()
    {
        var page = await server.OpenAsync("/components/chart");

        var widths = await page.Locator("#pie-and-donut svg").EvaluateAllAsync<double[]>("charts => charts.filter(c => c.getBoundingClientRect().width > 40).map(c => c.getBoundingClientRect().height)");

        Assert.Equal(2, widths.Length);
        Assert.InRange(widths[0] / widths[1], 0.95, 1.05);
    }

    [Fact(Skip = DemoRoutes.Issue + "149")]
    public async Task Chart_labels_are_the_same_size_however_wide_the_chart_is()
    {
        var page = await server.OpenAsync("/components/chart");
        const string LabelHeight = "charts => charts[0].querySelector('text').getBoundingClientRect().height";
        var wide = await page.Locator("#bar-chart svg:has(text)").EvaluateAllAsync<double>(LabelHeight);

        await page.GotoReadyAsync("/components");
        var narrow = await page.Locator(".sink-tile svg:has(text)").EvaluateAllAsync<double>(LabelHeight);

        Assert.InRange(wide / narrow, 0.8, 1.25);
    }

    [Fact]
    public async Task The_multi_step_form_can_be_finished()
    {
        var page = await server.OpenAsync("/components/stepper");
        var demo = page.Locator("#multi-step-form .demo-section__preview");
        await demo.GetByLabel("Full name").FillAsync("Grace Hopper");
        await demo.GetByLabel("Email").FillAsync("grace@example.com");
        await demo.GetByRole(AriaRole.Button, new() { Name = "Next" }).ClickAsync();
        await demo.GetByLabel("Job title").FillAsync("Admiral");
        await demo.GetByLabel("Team").FillAsync("Navy");
        await demo.GetByRole(AriaRole.Button, new() { Name = "Next" }).ClickAsync();
        await Assertions.Expect(demo.Locator(".demo-summary")).ToContainTextAsync("Admiral");

        await demo.GetByRole(AriaRole.Button, new() { Name = "Finish" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToBeVisibleAsync();
        await Assertions.Expect(demo).ToContainTextAsync("Step 1 of 3");
        await Assertions.Expect(demo).ToBeInViewportAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    private const string RecordPopovers = """
        window.moved = [];
        const show = HTMLElement.prototype.showPopover;
        const where = element => { const { x, y } = element.getBoundingClientRect(); return `${Math.round(x)},${Math.round(y)}`; };
        HTMLElement.prototype.showPopover = function (...args) {
            show.apply(this, args);
            // By now whatever showed it has finished, and the next frame could be painted.
            queueMicrotask(() => {
                const first = where(this);
                requestAnimationFrame(() => setTimeout(() => requestAnimationFrame(() => {
                    if (where(this) !== first) {
                        moved.push(`${this.id || this.className}: ${first} -> ${where(this)}`);
                    }
                })));
            });
        };
        """;

    [Theory]
    [InlineData("/components/autocomplete", "input[role=combobox]", true)]
    [InlineData("/components/tooltip", "#text button", false)]
    [InlineData("/components/document-editor", "[data-e=document-editor] button:has-text('Insert')", true)]
    [InlineData("/components/spreadsheet", "[data-e=spreadsheet] button:has-text('File')", true)]
    [InlineData("/components/presentation", "[data-e=presentation] button:has-text('Slide')", true)]
    public async Task What_a_control_pops_up_is_in_place_as_soon_as_it_shows(string route, string control, bool click)
    {
        var context = await server.NewContextAsync();
        await context.AddInitScriptAsync(RecordPopovers);
        var page = await context.NewPageAsync();
        await page.GotoReadyAsync(route);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var target = page.Locator(control).First;

        await (click ? target.ClickAsync() : target.HoverAsync());
        await page.WaitForFunctionAsync("() => document.querySelector(':popover-open')");
        await page.SettleAsync();
        await page.SettleAsync();

        Assert.Empty(await page.EvaluateAsync<string[]>("() => moved"));
    }
}
