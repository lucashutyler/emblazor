using System.Net;
using System.Text.RegularExpressions;
using Emblazor.Sample.Data;
using Emblazor.Sample.Gallery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class GalleryTests(SampleApp app)
{
    public static TheoryData<string, string> PagesInEveryTheme()
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in EmblazorThemes.All)
        {
            foreach (var route in DemoCatalog.All.Select(e => e.Route).Prepend(DemoCatalog.KitchenSinkRoute).Prepend("/"))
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

    [Theory]
    [InlineData("/")]
    [InlineData("/components/grid")]
    public async Task Components_in_the_header_opens_the_kitchen_sink(string from)
    {
        var html = await app.Open().GetAsync(from);

        Assert.Matches("<a href=\"/components\"[^>]*>Components</a>", html);
    }

    [Fact]
    public async Task The_kitchen_sink_previews_every_component()
    {
        var html = await app.Open().GetAsync(DemoCatalog.KitchenSinkRoute);

        var tiles = Regex.Matches(html, "sink-tile__title\"><a href=\"([^\"]+)\"").Select(m => m.Groups[1].Value);
        Assert.Equal(DemoCatalog.All.Select(e => e.Route).Order(), tiles.Order());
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
        Assert.Contains("_content/Emblazor/themes/bootstrap", html);
    }

    [Theory]
    [InlineData("http", false)]
    [InlineData("https", true)]
    public async Task Preference_cookies_are_secure_over_https(string scheme, bool secure)
    {
        var session = app.Open();

        var response = await session.Client.GetAsync($"{scheme}://localhost/gallery/preferences?theme=tailwind", TestContext.Current.CancellationToken);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Equal(secure, cookie.Contains("; secure", StringComparison.OrdinalIgnoreCase));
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
        Assert.Contains("data-e-mode=\"light\"", html);
    }

    [Fact]
    public async Task The_landing_page_reports_a_name_already_on_the_team_on_the_field()
    {
        var name = app.Data.People.Query().First().Name;
        var session = app.Open();
        await session.GetAsync("/");

        var result = await session.ActionAsync("eform-teammate", ("Teammate.Name", name), ("Teammate.Department", "Design"), ("Teammate.Salary", "90000"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal([$"{name} is already on the team."], result.ErrorsFor("Teammate.Name"));
    }

    [Fact]
    public async Task A_teammate_added_on_the_landing_page_tops_the_team_grid_with_a_toast()
    {
        var session = app.Open();
        await session.GetAsync("/");

        var result = await session.ActionAsync("eform-teammate", ("Teammate.Name", "Grace Hopper"), ("Teammate.Department", "Design"), ("Teammate.Salary", "90000"));

        Assert.True(result.Ok);
        var redirect = result.Json.GetProperty("redirect").GetString()!;
        Assert.EndsWith("/#try-it", redirect);
        var next = await session.GetAsync(redirect);
        Assert.Contains("Grace Hopper is on the team.", next);
        var grid = next[next.IndexOf("data-e-id=\"egrid-showcase\"", StringComparison.Ordinal)..];
        var firstRow = Regex.Match(grid, "<tr[^>]*data-e-key[^>]*>(.*?)</tr>", RegexOptions.Singleline).Groups[1].Value;
        Assert.Contains("Grace Hopper", firstRow);
    }

    [Fact]
    public async Task Demo_pages_show_their_source_snippets_and_api_tables()
    {
        var session = app.Open();

        var html = WebUtility.HtmlDecode(await session.GetAsync("/components/grid"));

        Assert.Contains("<EGrid TItem=\"Person\" Name=\"client\"", html);
        Assert.Contains(">GridDemo.razor</a>", html);
        Assert.Contains(">GridDemo.razor.cs</a>", html);
        Assert.Contains("private Task SaveAsync(RowUpdate<Person> update)", html);
        Assert.DoesNotContain("@* snippet:", html);
    }

    [Fact]
    public async Task Every_demo_shows_its_source_with_its_code_behind_and_no_code_block()
    {
        var session = app.Open();

        foreach (var entry in DemoCatalog.All)
        {
            var html = await session.GetAsync(entry.Route);
            var sections = Regex.Count(html, "<section class=\"demo-section\" id=");
            Assert.NotEqual(0, sections);
            Assert.True(sections == Regex.Count(html, "<details class=\"demo-section__code\""), $"{entry.Route}: a demo shows no source");

            var source = EmbeddedSource(entry.Page.Name + ".razor");
            Assert.DoesNotContain("@code", source);
            Assert.DoesNotContain("@inject", source);
        }
    }

    [Theory]
    [InlineData("true", "https://fancy-space-5180.app.github.dev/")]
    [InlineData("false", "http://localhost/")]
    public async Task Only_in_a_codespace_are_links_built_from_the_forwarded_address(string codespaces, string origin)
    {
        using var gallery = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.UseSetting("CODESPACES", codespaces));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/components/tabs");
        request.Headers.Add("X-Forwarded-Host", "fancy-space-5180.app.github.dev");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var response = await gallery.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains($"href=\"{origin}components/tabs?tab=billing\"", html);
    }

    [Fact]
    public async Task The_gallery_links_to_the_playground()
    {
        var html = await app.Open().GetAsync("/components/grid");

        Assert.Contains($"href=\"{GalleryLinks.Playground}\"", html);
    }

    private static string EmbeddedSource(string fileName)
    {
        using var reader = new StreamReader(typeof(DemoCatalog).Assembly.GetManifestResourceStream($"demo:{fileName}")!);
        return reader.ReadToEnd();
    }

    [Fact]
    public async Task Every_parameter_in_the_api_tables_has_a_description()
    {
        var session = app.Open();

        foreach (var entry in DemoCatalog.All)
        {
            var html = await session.GetAsync(entry.Route);
            foreach (Match table in Regex.Matches(html, "<table class=\"demo-api__table\".*?<tbody>(.*?)</tbody>", RegexOptions.Singleline))
            {
                var undescribed = Regex.Matches(table.Groups[1].Value, "<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline)
                    .Where(row => Regex.IsMatch(row.Groups[1].Value, @"<td[^>]*>\s*</td>\s*$"))
                    .Select(row => Regex.Match(row.Groups[1].Value, "<code[^>]*>([^<]+)</code>").Groups[1].Value);
                Assert.True(!undescribed.Any(), $"{entry.Route}: {string.Join(", ", undescribed)}");
            }
        }
    }
}
