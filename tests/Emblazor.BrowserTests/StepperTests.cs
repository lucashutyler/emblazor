namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class StepperTests(SampleServer server)
{
    private static Task<bool> PanelHasFocus(IPage page) =>
        page.EvaluateAsync<bool>("() => document.activeElement?.hasAttribute('data-e-step-panel') === true");

    [Fact]
    public async Task Next_and_Back_change_the_step_in_the_url_and_move_focus_to_the_step()
    {
        var page = await server.OpenAsync("/components/stepper");
        var stepper = page.Locator("[data-e-id='estepper-setup']");
        var loads = new List<string>();
        page.Request += (_, request) =>
        {
            if (request.ResourceType == "document" || (request.Headers.TryGetValue("accept", out var accept) && accept.Contains("blazor-enhanced-nav")))
            {
                loads.Add(request.Url);
            }
        };

        await stepper.Locator("[data-e-step-next]").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"setup\.step=2"));
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "2");
        await Assertions.Expect(stepper.Locator("[data-e-step-panel]")).ToContainTextAsync("AddEmblazor()");
        await Assertions.Expect(stepper.Locator("ol > li").Nth(0)).ToHaveAttributeAsync("data-state", "complete");
        await page.WaitForFunctionAsync("() => document.activeElement?.hasAttribute('data-e-step-panel') === true");

        await stepper.Locator("[data-e-step-back]").ClickAsync();

        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "1");
        await Assertions.Expect(page).Not.ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"setup\.step"));
        Assert.True(await PanelHasFocus(page));
        Assert.Empty(loads);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task The_browser_back_button_returns_to_the_previous_step()
    {
        var page = await server.OpenAsync("/components/stepper");
        var stepper = page.Locator("[data-e-id='estepper-setup']");

        await stepper.Locator("[data-e-step-next]").ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "2");
        await page.GoBackAsync();

        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "1");
        await Assertions.Expect(page).Not.ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"setup\.step"));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_multi_step_form_validates_each_step_and_carries_the_answers_to_the_end()
    {
        var page = await server.OpenAsync("/components/stepper#multi-step-form");
        var stepper = page.Locator("[data-e-id='estepper-hire']");
        var next = stepper.Locator("[data-e-step-next]");

        await next.ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-error-for='_hire.Profile.Name']")).ToBeVisibleAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "profile");

        await page.Locator("input[name='_hire.Profile.Name']").FillAsync("Grace Hopper");
        await page.Locator("input[name='_hire.Profile.Email']").FillAsync("grace@example.com");
        await next.ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "role");

        await page.Locator("input[name='_hire.Role.Title']").FillAsync("Admiral");
        await page.Locator("input[name='_hire.Role.Team']").FillAsync("Compilers");
        await next.ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "confirm");
        await Assertions.Expect(stepper.Locator("[data-e-step-panel]")).ToContainTextAsync("grace@example.com");

        await next.ClickAsync();
        await Assertions.Expect(stepper).ToHaveAttributeAsync("data-e-step", "profile");
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Grace Hopper joins Compilers as Admiral.");
        Assert.Empty(server.ErrorsOn(page));
    }
}
