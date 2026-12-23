extern alias Bootstrap;
extern alias Shadcn;
extern alias Tailwind;

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using BootstrapApp = Bootstrap::Emblazor.Sample.Bootstrap.Components.App;
using ShadcnApp = Shadcn::Emblazor.Sample.Shadcn.Components.App;
using TailwindApp = Tailwind::Emblazor.Sample.Tailwind.Components.App;

namespace Emblazor.IntegrationTests;

/// <summary>Every page of the framework samples renders, in its theme, with stylesheets that can be fetched.</summary>
public sealed partial class FrameworkSampleTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/documents")]
    [InlineData("/onboarding")]
    public Task The_bootstrap_sample_serves(string path) =>
        AssertServesAsync<BootstrapApp>(path, "btn", "_content/Emblazor/themes/bootstrap", "lib/bootstrap/bootstrap");

    [Theory]
    [InlineData("/")]
    [InlineData("/documents")]
    [InlineData("/onboarding")]
    public Task The_tailwind_sample_serves(string path) => AssertServesAsync<TailwindApp>(path, "rounded-md", "app");

    [Theory]
    [InlineData("/")]
    [InlineData("/documents")]
    [InlineData("/onboarding")]
    public Task The_shadcn_sample_serves(string path) => AssertServesAsync<ShadcnApp>(path, "border-input", "app");

    private static async Task AssertServesAsync<TApp>(string path, string themeClass, params string[] stylesheets) where TApp : class
    {
        await using var app = new WebApplicationFactory<TApp>();
        using var client = app.CreateClient();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Matches($"class=\"[^\"]*(?<![\\w-]){themeClass}(?![\\w-])", html);
        var linked = Stylesheet().Matches(html).Select(link => link.Groups[1].Value).ToList();
        Assert.All(stylesheets, expected => Assert.Contains(linked, href => href.TrimStart('/').StartsWith(expected, StringComparison.Ordinal)));
        Assert.DoesNotContain(linked, href => href.Contains("themes/default", StringComparison.Ordinal));
        foreach (var href in linked)
        {
            (await client.GetAsync(href, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        }
    }

    [GeneratedRegex("<link rel=\"stylesheet\" href=\"([^\"]+)\"")]
    private static partial Regex Stylesheet();
}
