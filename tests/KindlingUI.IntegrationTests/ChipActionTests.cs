using System.Net;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class ChipActionTests(SampleApp app)
{
    private async Task<PageSession> OpenAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/overlays");
        return session;
    }

    [Fact]
    public async Task Removing_a_chip_runs_OnRemove_and_returns_json()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("kchip-design");

        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.True(result.Ok);
        Assert.Contains("Removed Design", result.Body);
    }

    [Fact]
    public async Task A_failed_removal_is_reported_so_the_chip_can_come_back()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("kchip-broken");

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Without_javascript_removal_posts_and_redirects_back()
    {
        var session = await OpenAsync();

        var response = await session.PlainPostAsync("kchip-design");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("Removed Design", await session.GetAsync("/probe/overlays"));
    }

    [Fact]
    public async Task A_client_only_chip_has_no_form_to_post()
    {
        var session = await OpenAsync();

        Assert.DoesNotContain("data-k-form=\"kchip\"", session.Html);
    }
}
