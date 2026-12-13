namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class StepperTests(SampleServer server)
{
    private static Task<bool> PanelHasFocus(IPage page) =>
        page.EvaluateAsync<bool>("() => document.activeElement?.hasAttribute('data-k-step-panel') === true");

    [Fact]
    public async Task Next_and_Back_change_the_step_in_the_url_and_move_focus_to_the_step()
    {
        var page = await server.OpenAsync("/components/stepper");
        var stepper = page.Locator("[data-k-id='kstepper-setup']");

        await stepper.Locator("[data-k-step-next]").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"setup\.step=2"));
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-k-step", "2");
        await Assertions.Expect(stepper.Locator("[data-k-step-panel]")).ToContainTextAsync("AddKindlingUI()");
        await Assertions.Expect(stepper.Locator("ol > li").Nth(0)).ToHaveAttributeAsync("data-state", "complete");
        await page.WaitForFunctionAsync("() => document.activeElement?.hasAttribute('data-k-step-panel') === true");

        await stepper.Locator("[data-k-step-back]").ClickAsync();

        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-k-step", "1");
        Assert.DoesNotContain("setup.step", page.Url);
        Assert.True(await PanelHasFocus(page));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_multi_step_form_validates_each_step_and_carries_the_answers_to_the_end()
    {
        var page = await server.OpenAsync("/components/stepper#multi-step-form");
        var stepper = page.Locator("[data-k-id='kstepper-hire']");
        var next = stepper.Locator("[data-k-step-next]");

        await next.ClickAsync();
        await Assertions.Expect(page.Locator("[data-k-error-for='_profile.Name']")).ToBeVisibleAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-k-step", "profile");

        await page.Locator("input[name='_profile.Name']").FillAsync("Grace Hopper");
        await page.Locator("input[name='_profile.Email']").FillAsync("grace@example.com");
        await next.ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-k-step", "role");

        await page.Locator("input[name='_role.Title']").FillAsync("Admiral");
        await page.Locator("input[name='_role.Team']").FillAsync("Compilers");
        await next.ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-k-step", "confirm");
        await Assertions.Expect(stepper.Locator("[data-k-step-panel]")).ToContainTextAsync("grace@example.com");

        await next.ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-k-step", "profile");
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync("Grace Hopper joins Compilers as Admiral.");
        Assert.Empty(server.ErrorsOn(page));
    }
}
