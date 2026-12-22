using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class GridAllRowsTests(SampleApp app)
{
    private async Task<string> RegionAsync(string path, string grid, bool allRows)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Emblazor-Region", grid);
        if (allRows)
        {
            request.Headers.Add("Emblazor-All-Rows", grid);
        }

        var response = await app.Open().Client.SendAsync(request, TestContext.Current.CancellationToken);
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return json.RootElement.GetProperty("regions").GetProperty(grid).GetString()!;
    }

    private static int Rows(string region) => Regex.Count(region, "<tr[^>]*data-e-key=");

    [Theory]
    [InlineData("egrid-lab", 64)]
    [InlineData("egrid-provided", null)]
    public async Task A_grid_that_exports_or_selects_many_hands_over_every_row_when_asked(string grid, int? rows)
    {
        var page = await RegionAsync("/probe/grid-lab", grid, allRows: false);
        var all = await RegionAsync("/probe/grid-lab", grid, allRows: true);

        Assert.True(Rows(page) <= 5);
        // The provided grid neither exports nor selects, so it answers as for any query.
        Assert.Equal(rows ?? Rows(page), Rows(all));
    }

    [Fact]
    public async Task Selected_keys_that_are_not_a_list_are_rejected()
    {
        var session = app.Open();
        await session.GetAsync("/probe/grid-lab");

        var result = await session.ActionAsync("egrid-lab", ("e.action", "select"), ("e.keys", "{\"not\":1}"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
    }
}
