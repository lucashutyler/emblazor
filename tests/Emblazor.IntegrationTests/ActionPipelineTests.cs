using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class ActionPipelineTests(SampleApp app)
{
    [Fact]
    public async Task A_page_can_tell_that_it_is_handling_an_action()
    {
        var session = app.Open();
        var page = await session.GetAsync("/probe/action-request");

        var result = await session.ActionAsync("ebutton-report");

        Assert.Contains("Loaded for display", page);
        Assert.Equal("Action, summary ''", result.Json.GetProperty("toasts")[0].GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("data-e-asset=\"core\"")]
    [InlineData("data-e-asset=\"script\"")]
    [InlineData("data-e-template=\"toast\"")]
    [InlineData("data-e-template=\"confirm\"")]
    [InlineData("data-e-toasts")]
    public async Task A_page_with_many_components_loads_the_assets_once(string asset)
    {
        var page = await app.Open().GetAsync("/probe/form-actions");

        Assert.Equal(1, Regex.Count(page, Regex.Escape(asset)));
    }

    [Theory]
    [InlineData("ebutton-hello")]
    [InlineData("ebutton-boom")]
    public async Task Action_responses_are_never_cached(string form)
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var response = await session.PostAsync(form, [], action: true);

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task A_button_action_returns_its_toasts_as_json()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("ebutton-hello");

        Assert.True(result.Ok);
        Assert.Contains("Hello from the server", result.Body);
    }

    [Fact]
    public async Task An_exception_in_a_handler_becomes_a_json_server_error()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("ebutton-boom");

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task A_plain_post_redirects_back_and_carries_toasts_to_the_next_page()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var response = await session.PlainPostAsync("ebutton-hello");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        var next = await session.GetAsync("/probe");
        Assert.Contains("Hello from the server", next);
        var after = await session.GetAsync("/probe");
        Assert.DoesNotContain("Hello from the server", after);
    }

    [Fact]
    public async Task A_redirect_before_the_handler_ran_is_a_failure_that_names_the_target()
    {
        var session = app.Open();
        await session.GetAsync("/probe/expired-sign-in");

        var result = await session.ActionAsync("eswitch-active", ("active", "true"));

        Assert.Equal(HttpStatusCode.Unauthorized, result.Status);
        Assert.False(result.Ok);
        Assert.Equal("redirected", result.Json.GetProperty("code").GetString());
        Assert.EndsWith("/probe", result.Json.GetProperty("redirect").GetString());
    }

    [Fact]
    public async Task A_bad_antiforgery_token_has_a_code_of_its_own()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        using var content = new MultipartFormDataContent { { new StringContent("ebutton-hello"), "_handler" }, { new StringContent("stale"), "__RequestVerificationToken" } };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/probe") { Content = content };
        request.Headers.Add("Emblazor-Action", "1");
        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"code\":\"antiforgery\"", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Posting_to_a_form_the_page_does_not_have_is_rejected()
    {
        var session = app.Open();
        await session.GetAsync("/probe");
        var token = session.TokenFor("ebutton-hello");

        using var content = new MultipartFormDataContent
        {
            { new StringContent("ebutton-missing"), "_handler" },
            { new StringContent(token), "__RequestVerificationToken" },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/probe") { Content = content };
        request.Headers.Add("Emblazor-Action", "1");
        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("No form named 'ebutton-missing'", JsonDocument.Parse(body).RootElement.GetProperty("error").GetString());
        Assert.DoesNotContain("antiforgery", body);
    }

    [Fact]
    public async Task A_form_over_the_servers_limits_is_not_reported_as_an_antiforgery_failure()
    {
        var session = app.Open();
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("ebutton-hello", [.. Enumerable.Range(0, 1100).Select(i => ($"v.f{i}", "x"))]);

        Assert.False(result.Ok);
        Assert.Contains("too large", result.Error);
        Assert.False(result.Json.TryGetProperty("code", out _));
    }

    [Fact]
    public async Task A_handler_exception_is_recorded_on_the_requests_trace()
    {
        var recorded = new TaskCompletionSource();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.Status == ActivityStatusCode.Error && activity.Events.Any(e => e.Tags.Any(tag => tag.Value is "Kaboom")))
                {
                    recorded.TrySetResult();
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
        var session = app.Open();
        await session.GetAsync("/probe");

        await session.ActionAsync("ebutton-boom");

        // The server stops a request's activity after the response is out, so the client can get there first.
        await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_redirect_carries_only_the_newest_five_toasts()
    {
        var session = app.Open();
        await session.GetAsync("/probe/redirect");

        await session.ActionAsync("ebutton-many");
        var next = await session.GetAsync("/probe");

        Assert.DoesNotContain("Toast number 2.", next);
        for (var i = 3; i <= 7; i++)
        {
            Assert.Contains($"Toast number {i}.", next);
        }
    }

    [Fact]
    public async Task Long_carried_toasts_are_cut_short_to_fit_in_the_cookie()
    {
        var session = app.Open();
        await session.GetAsync("/probe/redirect");

        var response = await session.PostAsync("ebutton-long", [], action: true);
        var cookie = ToastCookie(response);
        var next = await session.GetAsync("/probe");

        Assert.InRange(cookie.Length, 1, 4096);
        Assert.Contains("Short and sweet.", next);
        Assert.Contains("Accents", next);
        Assert.Contains("é…", WebUtility.HtmlDecode(next));
    }

    [Theory]
    [InlineData("", "path=/;")]
    [InlineData("/base", "path=/base;")]
    public async Task The_toast_cookie_is_scoped_to_the_path_base(string pathBase, string expected)
    {
        var session = app.Open();
        await session.GetAsync(pathBase + "/probe/redirect");

        var response = await session.PostAsync("ebutton-many", [], action: true);
        var next = await session.GetAsync(pathBase + "/probe");

        Assert.Contains(expected, ToastCookie(response));
        Assert.Contains($"data-e-cookie-path=\"{(pathBase.Length == 0 ? "/" : pathBase)}\"", next);
    }

    private static string ToastCookie(HttpResponseMessage response) =>
        Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("emblazor-toasts=", StringComparison.Ordinal));

    [Fact]
    public async Task A_cookie_sign_in_challenge_is_not_a_successful_action()
    {
        using var lapsed = app.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
            services.AddSingleton<IStartupFilter, ChallengePosts>();
        }));
        var session = new PageSession(lapsed.CreateClient(new() { AllowAutoRedirect = false }));
        await session.GetAsync("/probe");

        var result = await session.ActionAsync("ebutton-hello");

        Assert.Equal(HttpStatusCode.Unauthorized, result.Status);
        Assert.False(result.Ok);
        Assert.Contains("/Account/Login", result.Json.GetProperty("redirect").GetString());
    }

    private sealed class ChallengePosts : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) => HttpMethods.IsPost(context.Request.Method) ? context.ChallengeAsync() : following(context));
            next(app);
        };
    }

    [Fact]
    public async Task Response_compression_does_not_garble_action_and_region_responses()
    {
        using var compressing = app.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddResponseCompression(options => options.EnableForHttps = true);
            services.AddSingleton<IStartupFilter, CompressResponses>();
        }));
        var client = compressing.CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip");
        var page = await client.GetAsync("/probe", TestContext.Current.CancellationToken);
        Assert.Equal("gzip", Assert.Single(page.Content.Headers.ContentEncoding));
        client.DefaultRequestHeaders.Remove("Accept-Encoding");
        var session = new PageSession(client);
        await session.GetAsync("/probe/grid");
        client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip");

        var response = await session.PostAsync("egrid-people", [("e.action", "update"), ("e.key", "23"), ("v.Active", "true")], action: true);
        using var query = new HttpRequestMessage(HttpMethod.Get, "/probe/grid") { Headers = { { "Emblazor-Region", "egrid-paged" } } };
        var queried = await client.SendAsync(query, TestContext.Current.CancellationToken);

        Assert.Empty(response.Content.Headers.ContentEncoding);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;
        Assert.StartsWith("<tr ", body.GetProperty("region").GetString());
        Assert.Empty(queried.Content.Headers.ContentEncoding);
        Assert.Contains("egrid-paged", await queried.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    private sealed class CompressResponses : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UseResponseCompression();
            next(app);
        };
    }
}
