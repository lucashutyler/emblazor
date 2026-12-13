using System.Net;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class MenuActionTests(SampleApp app)
{
    private const string Form = "kmenu-file";

    private async Task<PageSession> OpenAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/overlays");
        return session;
    }

    [Fact]
    public async Task An_action_item_runs_its_OnClick_and_returns_json()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form, ("k.item", "archive"));

        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.True(result.Ok);
        Assert.Contains("Archived the file", result.Body);
        Assert.DoesNotContain("<html", result.Body);
    }

    [Fact]
    public async Task The_posted_item_name_picks_which_handler_runs()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form, ("k.item", "duplicate"));

        Assert.Contains("Duplicated the file", result.Body);
        Assert.DoesNotContain("Archived", result.Body);
    }

    [Fact]
    public async Task Each_menu_rendered_in_a_loop_runs_the_handler_for_its_own_row()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("kmenu-row-2", ("k.item", "archive"));

        Assert.True(result.Ok);
        Assert.Contains("Archived row 2", result.Body);
    }

    [Fact]
    public async Task A_disabled_item_is_refused_even_when_its_name_is_posted()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form, ("k.item", "lock"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.False(result.Ok);
        Assert.DoesNotContain("Locked the file", result.Body);
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("Open probe")]
    [InlineData("")]
    public async Task Names_that_are_not_action_items_are_refused(string name)
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form, ("k.item", name));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Equal("Unknown menu item.", result.Error);
    }

    [Fact]
    public async Task A_post_without_an_item_is_refused()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form);

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.False(result.Ok);
    }

    [Fact]
    public async Task A_failing_handler_becomes_a_json_server_error()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form, ("k.item", "explode"));

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Without_javascript_an_item_posts_the_form_and_redirects_back_with_its_toast()
    {
        var session = await OpenAsync();

        var response = await session.PlainPostAsync(Form, ("k.item", "archive"));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        var next = await session.GetAsync("/probe/overlays");
        Assert.Contains("Archived the file", next);
    }

    [Fact]
    public async Task Actions_need_the_antiforgery_token()
    {
        var session = await OpenAsync();

        var response = await session.PostAsync(Form, [("k.item", "archive")], action: true, includeToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Archived the file", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Menus_of_links_render_no_form_so_they_need_no_name()
    {
        var session = await OpenAsync();

        Assert.Contains("data-k-form=\"kmenu-file\"", session.Html);
        Assert.DoesNotContain("data-k-form=\"kmenu\"", session.Html);
    }
}
