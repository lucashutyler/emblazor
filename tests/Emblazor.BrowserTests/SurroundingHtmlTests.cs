namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class SurroundingHtmlTests(SampleServer server)
{
    [Fact]
    public async Task Components_leave_the_paragraph_around_them_whole()
    {
        var page = await server.OpenAsync("/probe/inline");

        await Assertions.Expect(page.Locator("#first")).ToContainTextAsync("and trailing text.");
        await Assertions.Expect(page.Locator("#actions")).ToContainTextAsync("it.");
        await page.GetByRole(AriaRole.Button, new() { Name = "run" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Ran");
        Assert.True(await page.Locator("#first [data-e-toast]").IsVisibleAsync());
    }

    [Fact]
    public async Task Without_javascript_an_action_button_in_a_paragraph_still_posts()
    {
        await using var context = await server.NewContextAsync(new() { JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/probe/inline");

        await page.GetByRole(AriaRole.Button, new() { Name = "run" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Ran");
        await Assertions.Expect(page.Locator("#actions")).ToContainTextAsync("it.");
    }

    [Fact]
    public async Task Action_components_leave_the_form_around_them_whole()
    {
        var page = await server.OpenAsync("/probe/form-actions");

        Assert.True(await page.EvaluateAsync<bool>("""
            () => [...document.querySelectorAll('#eform-edit-form input:not([type=hidden]), #eform-edit-form button[type=submit]:not([form])')]
                .every(control => control.form?.id === 'eform-edit-form')
            """));
        await page.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Deleted");
        await page.GetByLabel("Name").FillAsync("Ada");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]").Last).ToContainTextAsync("Saved Ada");
    }
}
