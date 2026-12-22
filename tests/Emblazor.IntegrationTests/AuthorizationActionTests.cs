using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class AuthorizationActionTests(SampleApp app) : IDisposable
{
    private const string RoleHeader = "X-Role";

    // Challenge and forbid behave as cookie authentication does, while a header says who is signed in.
    private readonly WebApplicationFactory<Program> _secured = app.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options => options.ForwardAuthenticate = nameof(RoleHeaderAuthentication))
            .AddScheme<AuthenticationSchemeOptions, RoleHeaderAuthentication>(nameof(RoleHeaderAuthentication), null);
        services.AddAuthorization();
    }));

    [Fact]
    public async Task A_signed_in_user_with_the_role_runs_the_action()
    {
        var session = await OpenAsAsync("editor");

        var result = await session.ActionAsync("ebutton-publish");

        Assert.True(result.Ok, result.Body);
        Assert.Contains("handler ran: publish", result.Body);
    }

    [Theory]
    [InlineData(null, "/Account/Login")]
    [InlineData("guest", "/Account/AccessDenied")]
    public async Task An_action_is_challenged_or_forbidden_like_the_page(string? role, string destination)
    {
        var session = await OpenAsAsync("editor");
        SignIn(session, role);

        var result = await session.ActionAsync("ebutton-publish");

        Assert.Equal(HttpStatusCode.Unauthorized, result.Status);
        Assert.False(result.Ok);
        Assert.Equal("redirected", result.Json.GetProperty("code").GetString());
        Assert.Contains(destination, result.Json.GetProperty("redirect").GetString());
        Assert.DoesNotContain("handler ran", result.Body);
    }

    [Theory]
    [InlineData(null, "/Account/Login")]
    [InlineData("guest", "/Account/AccessDenied")]
    public async Task A_plain_post_is_challenged_or_forbidden_too(string? role, string destination)
    {
        var session = await OpenAsAsync("editor");
        SignIn(session, role);

        var response = await session.PlainPostAsync("ebutton-publish");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains(destination, response.Headers.Location?.ToString());
        SignIn(session, "editor");
        Assert.DoesNotContain("handler ran", await session.GetAsync("/probe/authorized"));
    }

    [Fact]
    public async Task A_control_the_page_does_not_render_for_a_user_cannot_be_posted_to()
    {
        var session = await OpenAsAsync("admin");
        var token = session.TokenFor("ebutton-purge");
        SignIn(session, "editor");

        using var content = new MultipartFormDataContent { { new StringContent("ebutton-purge"), "_handler" }, { new StringContent(token), "__RequestVerificationToken" } };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/probe/authorized") { Content = content };
        request.Headers.Add("Emblazor-Action", "1");
        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("handler ran", body);
    }

    public void Dispose() => _secured.Dispose();

    private async Task<PageSession> OpenAsAsync(string role)
    {
        var session = new PageSession(_secured.CreateClient(new() { AllowAutoRedirect = false }));
        SignIn(session, role);
        await session.GetAsync("/probe/authorized");
        return session;
    }

    private static void SignIn(PageSession session, string? role)
    {
        session.Client.DefaultRequestHeaders.Remove(RoleHeader);
        if (role is not null)
        {
            session.Client.DefaultRequestHeaders.Add(RoleHeader, role);
        }
    }

    private sealed class RoleHeaderAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var role = Request.Headers[RoleHeader].ToString();
            if (role.Length == 0)
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "Ada"), new Claim(ClaimTypes.Role, role)], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
