namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class RightToLeftTests(SampleServer server)
{
    public static TheoryData<string> Themes() => ["default", "bootstrap", "tailwind", "shadcn"];

    private async Task<IPage> OpenAsync(string theme)
    {
        var page = await server.OpenAsync($"/gallery/preferences?theme={theme}&returnUrl=%2Fprobe%2Frtl");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return page;
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public async Task Menus_open_from_the_side_the_text_starts_on(string theme)
    {
        var page = await OpenAsync(theme);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "الإجراءات" });

        await trigger.ClickAsync();

        // The popover is placed on its toggle event, just after it shows.
        await page.WaitForFunctionAsync("""
            () => {
                const menu = document.querySelector('[role=menu]:popover-open');
                const button = document.querySelector(`[popovertarget="${menu?.id}"]`);
                return button && Math.abs(button.getBoundingClientRect().right - menu.getBoundingClientRect().right) <= 2;
            }
            """);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public async Task A_switch_that_is_on_has_its_thumb_at_the_end(string theme)
    {
        var page = await OpenAsync(theme);
        var toggle = page.GetByRole(AriaRole.Switch);

        // Bootstrap draws the thumb as the checkbox's background and leaves mirroring it to its own right-to-left build.
        if (theme == "bootstrap")
        {
            return;
        }

        await Assertions.Expect(toggle).ToBeCheckedAsync();
        var thumbIsAtTheEnd = """
            element => {
                const thumb = element.nextElementSibling.getBoundingClientRect();
                const track = element.getBoundingClientRect();
                return thumb.left >= track.left - 1 && thumb.left + thumb.width / 2 < track.left + track.width / 2;
            }
            """;
        Assert.True(await toggle.EvaluateAsync<bool>(thumbIsAtTheEnd));
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public async Task Arrow_keys_are_mirrored_in_tabs_and_trees(string theme)
    {
        var page = await OpenAsync(theme);

        await page.GetByRole(AriaRole.Tab, new() { Name = "الملف الشخصي" }).FocusAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(page.GetByRole(AriaRole.Tab, new() { Name = "الفواتير" })).ToBeFocusedAsync();

        var folder = page.Locator("[role=treeitem][data-e-key='المستندات']");
        await folder.FocusAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(folder).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(folder).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Empty(server.ErrorsOn(page));
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public async Task The_page_does_not_scroll_sideways(string theme)
    {
        var page = await OpenAsync(theme);

        Assert.True(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"));
        await page.ScreenshotAsync(new() { Path = Path.Combine(Path.GetTempPath(), $"emblazor-rtl-{theme}.png"), FullPage = true });
    }
}
