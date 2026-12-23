namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class ForcedColorsTests(SampleServer server)
{
    public static TheoryData<string> Themes() => ["default", "bootstrap", "tailwind", "shadcn"];

    [Theory]
    [MemberData(nameof(Themes))]
    public async Task A_focused_field_and_the_switch_stay_visible_in_forced_colors(string theme)
    {
        await using var context = await server.NewContextAsync(new() { ForcedColors = ForcedColors.Active });
        var page = await context.NewPageAsync();
        await page.GotoReadyAsync($"/gallery/preferences?theme={theme}&returnUrl=%2Fcomponents%2Fcheckbox-and-switch");
        var toggle = page.Locator("input[role=switch]:not(:disabled)").First;

        await page.Keyboard.PressAsync("Tab");
        await toggle.FocusAsync();

        Assert.NotEqual("none", await StyleOf(toggle, "outlineStyle"));
        Assert.NotEqual("0px", await StyleOf(toggle, "outlineWidth"));
        // The off switch needs an edge of its own, since forced colors takes away the fill that drew it.
        Assert.NotEqual("0px", await StyleOf(toggle, "borderTopWidth"));
    }

    [Fact]
    public async Task Reduced_motion_stops_the_default_themes_entrances()
    {
        await using var context = await server.NewContextAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var page = await context.NewPageAsync();
        await page.GotoReadyAsync("/components/dialog");

        await page.GetByRole(AriaRole.Button, new() { Name = "Read the terms" }).ClickAsync();

        Assert.Equal("none", await StyleOf(page.Locator("dialog[open]"), "animationName"));
    }

    private static Task<string> StyleOf(ILocator element, string property) =>
        element.EvaluateAsync<string>($"element => getComputedStyle(element).{property}");
}
