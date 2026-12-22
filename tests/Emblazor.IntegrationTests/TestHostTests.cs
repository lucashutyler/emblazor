using System.Net;
using System.Reflection;
using Emblazor.TestHost;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class TestHostTests(SampleApp app)
{
    private static readonly string[] ProbeRoutes = typeof(TestHostExtensions).Assembly.GetTypes()
        .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
        .Select(route => route.Template)
        .ToArray();

    [Fact]
    public async Task The_gallery_ships_none_of_the_probe_pages()
    {
        using var gallery = new WebApplicationFactory<Program>();
        var client = gallery.CreateClient();

        Assert.Contains("/probe", ProbeRoutes);
        foreach (var route in ProbeRoutes)
        {
            var response = await client.GetAsync(route, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        Assert.DoesNotContain(typeof(Program).Assembly.GetTypes(), type => type.Name.EndsWith("Probe", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_one_test_changes_is_not_seen_by_another()
    {
        var mine = app.Data;
        var theirs = app.Services.GetRequiredService<TestDataSets>().For("another test");
        var person = mine.People.Find(1)!;
        person.Name = "Changed here";
        mine.People.Save(person);

        var other = app.Open();
        other.Client.DefaultRequestHeaders.Remove(TestDataSets.Header);
        other.Client.DefaultRequestHeaders.Add(TestDataSets.Header, "another test");

        Assert.Contains("Changed here", await app.Open().GetAsync("/probe/grid"));
        Assert.DoesNotContain("Changed here", await other.GetAsync("/probe/grid"));
        Assert.NotEqual("Changed here", theirs.People.Find(1)!.Name);
    }
}
