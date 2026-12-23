using System.Text.Json;
using System.Text.RegularExpressions;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed partial class RegionIdTests(SampleApp app)
{
    [Fact]
    public async Task A_swapped_in_row_keeps_its_own_ids_and_takes_no_one_elses()
    {
        var session = app.Open();
        var page = await session.GetAsync("/probe/region-ids");
        var row = Rows().Matches(page).First(m => m.Value.Contains("data-e-key=\"2\"")).Value;

        var result = await session.ActionAsync("egrid-ids", ("e.action", "update"), ("e.key", "2"), ("v.Name", "Renamed"));

        Assert.NotEmpty(Ids(result.Region!));
        Assert.Equal(Ids(row), Ids(result.Region!));
        Assert.Equal(Ids(page).Distinct(), Ids(page));
    }

    [Fact]
    public async Task Lazily_loaded_tree_children_take_no_ids_already_on_the_page()
    {
        var session = app.Open();
        var page = await session.GetAsync("/probe/region-ids");

        var result = await session.ActionAsync("etree-ids", ("e.action", "expand"), ("e.key", "4"), ("e.level", "1"));

        Assert.NotEmpty(Ids(result.Region!));
        Assert.Empty(Ids(result.Region!).Intersect(Ids(page)));
    }

    [Fact]
    public async Task A_queried_region_renders_the_ids_the_page_load_does()
    {
        var session = app.Open();
        var page = await session.GetAsync("/probe/region-ids");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe/region-ids") { Headers = { { "Emblazor-Region", "eregion-extra" } } };

        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);
        var region = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .RootElement.GetProperty("regions").GetProperty("eregion-extra").GetString()!;

        Assert.Equal(["echip-eregion-extra-1", "echip-remove-eregion-extra-2"], Ids(region));
        Assert.Subset(Ids(page).ToHashSet(), Ids(region).ToHashSet());
    }

    private static string[] Ids(string html) => [.. IdAttribute().Matches(html).Select(m => m.Groups[1].Value)];

    [GeneratedRegex("\\sid=\"([^\"]*)\"")]
    private static partial Regex IdAttribute();

    [GeneratedRegex("""<tr [^>]*data-e-key=.*?</tr>""", RegexOptions.Singleline)]
    private static partial Regex Rows();
}
