using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Emblazor.IntegrationTests;

/// <summary>Actions behind the sample's Production pipeline: its exception handler and status code pages.</summary>
[Collection(nameof(SampleApp))]
public sealed class ProductionActionTests(SampleApp app) : IDisposable
{
    private readonly WebApplicationFactory<Program> _production = app.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

    private PageSession Open() => new(_production.CreateClient(new() { AllowAutoRedirect = false }));

    [Fact]
    public async Task A_handler_exception_is_a_json_error_without_its_detail()
    {
        var session = Open();
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("ebutton-boom");

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
        Assert.DoesNotContain("Kaboom", result.Body);
    }

    [Fact]
    public async Task An_exception_outside_a_handler_is_a_json_error_without_its_detail()
    {
        var session = Open();
        await session.GetAsync("/probe");
        var token = session.TokenFor("ebutton-hello");

        var result = await PostAsync(session, "/probe/render-error", "ebutton-go", token);

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
        Assert.DoesNotContain("Secret detail", result.Body);
    }

    [Fact]
    public async Task A_stale_token_keeps_its_code()
    {
        var session = Open();
        await session.GetAsync("/probe");

        var result = await PostAsync(session, "/probe", "ebutton-hello", "stale");

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Equal("antiforgery", result.Json.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_form_the_page_does_not_have_is_reported_as_that()
    {
        var session = Open();
        await session.GetAsync("/probe");
        var token = session.TokenFor("ebutton-hello");

        var result = await PostAsync(session, "/probe", "ebutton-missing", token);

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Contains("No form named", result.Error);
    }

    public void Dispose() => _production.Dispose();

    private static async Task<ActionResult> PostAsync(PageSession session, string path, string form, string token)
    {
        using var content = new MultipartFormDataContent { { new StringContent(form), "_handler" }, { new StringContent(token), "__RequestVerificationToken" } };
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add("Emblazor-Action", "1");
        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new ActionResult(response.StatusCode, System.Text.Json.JsonDocument.Parse(body).RootElement, body);
    }
}
