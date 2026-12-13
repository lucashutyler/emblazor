using System.Net;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class ActionPipelineTests(SampleApp app)
{
    [Fact]
    public async Task A_button_action_returns_its_toasts_as_json()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("kbutton-hello");

        Assert.True(result.Ok);
        Assert.Contains("Hello from the server", result.Body);
    }

    [Fact]
    public async Task An_exception_in_a_handler_becomes_a_json_server_error()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("kbutton-boom");

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task A_plain_post_redirects_back_and_carries_toasts_to_the_next_page()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var response = await session.PlainPostAsync("kbutton-hello");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        var next = await session.GetAsync("/probe");
        Assert.Contains("Hello from the server", next);
        var after = await session.GetAsync("/probe");
        Assert.DoesNotContain("Hello from the server", after);
    }

    [Fact]
    public async Task Posting_to_a_form_the_page_does_not_have_is_rejected()
    {
        var session = app.Open();
        await session.GetAsync("/probe");
        var token = session.TokenFor("kbutton-hello");

        using var content = new MultipartFormDataContent
        {
            { new StringContent("kbutton-missing"), "_handler" },
            { new StringContent(token), "__RequestVerificationToken" },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/probe") { Content = content };
        request.Headers.Add("Kindling-Action", "1");
        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"ok\":false", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
