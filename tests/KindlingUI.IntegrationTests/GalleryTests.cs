using System.Net;
using KindlingUI.Sample.Gallery;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class GalleryTests(SampleApp app)
{
    public static TheoryData<string, string> PagesInEveryTheme()
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in KindlingThemes.All)
        {
            foreach (var route in DemoCatalog.All.Select(e => e.Route).Prepend("/"))
            {
                data.Add(theme.Name, route);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(PagesInEveryTheme))]
    public async Task Every_gallery_page_renders_in_every_theme(string theme, string route)
    {
        var session = app.Open();
        await session.Client.GetAsync($"/gallery/preferences?theme={theme}", TestContext.Current.CancellationToken);

        var html = await session.GetAsync(route);

        Assert.Contains($"data-gallery-theme=\"{theme}\"", html);
        Assert.Contains("id=\"main\"", html);
    }

    [Fact]
    public async Task Choosing_a_theme_and_mode_sets_cookies_and_returns_to_the_page()
    {
        var session = app.Open();

        var response = await session.Client.GetAsync("/gallery/preferences?theme=bootstrap&mode=dark&returnUrl=%2Fcomponents%2Fgrid%3Fpage%3D2", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/components/grid?page=2", response.Headers.Location?.OriginalString);
        var html = await session.GetAsync("/components/grid");
        Assert.Contains("data-gallery-theme=\"bootstrap\"", html);
        Assert.Contains("data-bs-theme=\"dark\"", html);
        Assert.Contains("lib/bootstrap/bootstrap", html);
        Assert.Contains("_content/KindlingUI/themes/bootstrap", html);
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("components/grid")]
    public async Task The_preferences_endpoint_only_returns_to_local_pages(string returnUrl)
    {
        var session = app.Open();

        var response = await session.Client.GetAsync($"/gallery/preferences?theme=tailwind&returnUrl={Uri.EscapeDataString(returnUrl)}", TestContext.Current.CancellationToken);

        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Unknown_preference_values_are_ignored()
    {
        var session = app.Open();
        await session.Client.GetAsync("/gallery/preferences?theme=shadcn&mode=light", TestContext.Current.CancellationToken);

        await session.Client.GetAsync("/gallery/preferences?theme=%3Cscript%3E&mode=neon", TestContext.Current.CancellationToken);
        var html = await session.GetAsync("/");

        Assert.Contains("data-gallery-theme=\"shadcn\"", html);
        Assert.Contains("data-k-mode=\"light\"", html);
    }

    [Fact]
    public async Task The_landing_page_form_reports_a_taken_email_on_the_field()
    {
        var session = app.Open();
        await session.GetAsync("/");

        var result = await session.ActionAsync("kform-waitlist", ("Signup.Name", "Ada"), ("Signup.Email", "taken@example.com"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["That email is already on the list."], result.ErrorsFor("Signup.Email"));
    }

    [Fact]
    public async Task Demo_pages_show_their_source_snippets_and_api_tables()
    {
        var session = app.Open();

        var html = WebUtility.HtmlDecode(await session.GetAsync("/components/grid"));

        Assert.Contains("<KGrid TItem=\"Person\" Name=\"client\"", html);
        Assert.Contains("OnRowUpdated", html);
        Assert.DoesNotContain("@* snippet:", html);
    }
}
