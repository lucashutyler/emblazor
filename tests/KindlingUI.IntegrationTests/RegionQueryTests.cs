using System.Net;
using System.Text.Json;
using KindlingUI.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class RegionQueryTests(SampleApp app)
{
    private async Task<(HttpResponseMessage Response, JsonElement Body)> QueryAsync(string path, string region)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Kindling-Region", region);
        var response = await app.Open().Client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;
        return (response, body);
    }

    [Fact]
    public async Task A_region_query_returns_only_that_grid_rendered_for_the_url()
    {
        var (response, body) = await QueryAsync("/probe/grid?paged.sort=-Salary&paged.page=2", "kgrid-paged");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("Kindling-Region", response.Headers.Vary);
        var region = WebUtility.HtmlDecode(body.GetProperty("regions").GetProperty("kgrid-paged").GetString()!);
        Assert.StartsWith("<div", region);
        Assert.Contains("data-k-id=\"kgrid-paged\"", region);
        Assert.Contains("aria-sort=\"descending\"", region);
        Assert.Matches(@"11–20 of \d+ rows", region);
        Assert.DoesNotContain("kgrid-people", region);
        Assert.DoesNotContain("data-k-toasts", region);
    }

    [Fact]
    public async Task A_region_query_renders_the_stepper_at_the_step_in_the_url()
    {
        var (_, body) = await QueryAsync("/components/stepper?setup.step=2", "kstepper-setup");

        var region = body.GetProperty("regions").GetProperty("kstepper-setup").GetString()!;
        Assert.Contains("data-k-step=\"2\"", region);
        Assert.Contains("AddKindlingUI()", region);
    }

    [Fact]
    public async Task One_region_query_returns_a_paged_list_s_region_and_its_pager_for_the_new_page()
    {
        var names = app.Services.GetRequiredService<PeopleStore>().Query().OrderBy(p => p.Name).Select(p => p.Name).ToList();

        var (response, body) = await QueryAsync("/components/pagination?page=2", "kregion-people kpagination-people");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var regions = body.GetProperty("regions");
        var list = WebUtility.HtmlDecode(regions.GetProperty("kregion-people").GetString()!);
        Assert.StartsWith("<div", list);
        var shown = System.Text.RegularExpressions.Regex.Matches(list, "<li>([^<]+?) <span").Select(m => m.Groups[1].Value);
        Assert.Equal(names.Skip(6).Take(6), shown);
        var pager = regions.GetProperty("kpagination-people").GetString()!;
        Assert.StartsWith("<nav", pager);
        Assert.Matches("aria-current=\"page\"[^>]*>2<", pager);
    }

    [Fact]
    public async Task A_region_query_fails_when_any_requested_component_is_missing()
    {
        var (response, body) = await QueryAsync("/components/pagination", "kregion-people kregion-nowhere");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("kregion-nowhere", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task A_region_query_for_a_component_that_is_not_on_the_page_fails_clearly()
    {
        var (response, body) = await QueryAsync("/probe/grid", "kgrid-nowhere");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(body.GetProperty("ok").GetBoolean());
        Assert.Contains("kgrid-nowhere", body.GetProperty("error").GetString());
    }

    [Theory]
    [InlineData("<script>")]
    [InlineData("kgrid/paged")]
    [InlineData("ka kb kc kd ke kf kg kh ki")]
    public async Task A_region_query_for_something_that_is_not_a_component_id_is_rejected(string region)
    {
        var (response, body) = await QueryAsync("/probe/grid", region);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.GetProperty("ok").GetBoolean());
    }
}
