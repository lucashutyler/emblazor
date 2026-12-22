using System.Net;
using System.Text.RegularExpressions;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed partial class WrappedChildrenTests(SampleApp app)
{
    [Fact]
    public async Task Wrapped_grid_columns_render_in_markup_order_and_sort_from_the_url()
    {
        var session = app.Open();

        var html = await session.GetAsync("/probe/wrapped?wrapped.sort=Name");

        Assert.Equal(["Id", "Name", "Department"], HeaderPattern().Matches(html).Select(m => m.Groups["column"].Value));
        Assert.Contains("aria-sort=\"ascending\"", html);
        Assert.True(html.IndexOf("data-e-row-action=\"archive\"", StringComparison.Ordinal) < html.IndexOf("data-e-row-action=\"delete\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_wrapped_menu_item_runs_its_handler()
    {
        var session = app.Open();
        await session.GetAsync("/probe/wrapped");

        var result = await session.ActionAsync("emenu-wrapped", ("e.item", "archive"));

        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.True(result.Ok);
    }

    [GeneratedRegex("""<th scope="col"[^>]*data-e-col="(?<column>[^"]+)""")]
    private static partial Regex HeaderPattern();
}
