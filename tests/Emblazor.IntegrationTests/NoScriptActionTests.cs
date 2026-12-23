using System.Net;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class NoScriptActionTests(SampleApp app)
{
    private async Task<string> PlainAsync(PageSession session, string form, params (string, string)[] fields)
    {
        var response = await session.PlainPostAsync(form, fields);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_plain_post_of_a_confirmed_menu_item_asks_and_carries_the_item()
    {
        var session = app.Open();
        await session.GetAsync("/probe/confirm");

        var page = await PlainAsync(session, "emenu-more", ("e.item", "archive"));

        Assert.Contains("data-e-confirm-step", page);
        Assert.Contains("Archive it?", page);
        Assert.Contains("name=\"e.item\" value=\"archive\"", page);
        Assert.DoesNotContain("Archived.", page);
    }

    [Fact]
    public async Task The_runtimes_post_runs_at_once_because_it_already_asked()
    {
        var session = app.Open();
        await session.GetAsync("/probe/confirm");

        var result = await session.ActionAsync("emenu-more", ("e.item", "archive"));

        Assert.True(result.Ok);
        Assert.Contains("Archived.", result.Body);
    }

    [Fact]
    public async Task Typed_text_that_names_no_single_option_is_refused()
    {
        var session = app.Open();
        await session.GetAsync("/probe/autocomplete");

        var page = await PlainAsync(session, "eform-pick", ("Input.PersonId", "a"), ("Input.Department", "Design"), ("Input.City", ""));

        Assert.Contains("Type the full name of one option.", page);
    }
}
