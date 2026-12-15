using System.Text.Json;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class PresentationActionTests(SampleApp app)
{
    private const string Form = "kpresentation";
    private const string Set = """[{"op":"setElement","slide":"s1","element":"body","box":{"x":1,"y":2,"width":30,"height":40,"rotation":0}}]""";

    private readonly string _document = Guid.NewGuid().ToString("N");

    private async Task<PageSession> OpenAsync()
    {
        var page = app.Open();
        await page.GetAsync($"/probe/presentation?doc={_document}&editor=Ada");
        return page;
    }

    private (string, string)[] Fields(string client, long sequence = 1) =>
        [("k.doc", _document), ("k.client", client), ("k.seq", $"{sequence}"), ("k.since", "0"), ("k.from", "0")];

    private async Task<JsonElement> ReadAsync(PageSession page, string action) =>
        (await page.ActionAsync(Form, ("k.action", action), ("k.doc", _document), ("k.client", "reader"), ("k.since", "0"))).Json.GetProperty("data");

    [Fact]
    public async Task A_save_is_stored_read_back_whole_and_synced()
    {
        var page = await OpenAsync();

        var saved = await page.SaveAsync(Form, Set[..^1] + """,{"op":"checkout","slide":"s1","element":"body"}]""", Fields("a"));
        var loaded = await ReadAsync(page, "load");
        var synced = await ReadAsync(page, "sync");

        Assert.True(saved.Ok, saved.Body);
        Assert.Equal(30, loaded.GetProperty("content").GetProperty("slides")[0].GetProperty("elements")[1].GetProperty("box").GetProperty("width").GetDouble());
        Assert.Equal("setElement", synced.GetProperty("changes")[0].GetProperty("ops")[0].GetProperty("op").GetString());
        Assert.Equal(("s1/body", "Ada"), (synced.GetProperty("checkouts")[0].GetProperty("target").GetString(), synced.GetProperty("checkouts")[0].GetProperty("by").GetString()));
    }

    [Theory]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body"}]""")]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body","box":{"x":1,"y":2,"width":0,"height":40}}]""")]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body","box":{"x":1e9,"y":2,"width":10,"height":40}}]""")]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body","style":{"color":"red;background:url(//x)"}}]""")]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body","style":{"shape":"star"}}]""")]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body","text":[{"id":"b","kind":"paragraph","text":[{"text":"x","link":"javascript:alert(1)"}]}]}]""")]
    [InlineData("""[{"op":"setElement","slide":"s1","element":"body","text":[{"id":"b","kind":"image","image":{"source":"/a.png"}}]}]""")]
    [InlineData("""[{"op":"insertElement","slide":"s1","at":0,"element":{"id":"i","kind":"image","box":{"x":1,"y":2,"width":3,"height":4},"image":{"source":"data:image/svg+xml,x"}}}]""")]
    [InlineData("""[{"op":"insertSlide","at":0,"slide":{"id":"../x","elements":[]}}]""")]
    [InlineData("""[{"op":"insertSlide","at":0,"slide":{"id":"n","elements":[{"id":"a","kind":"text","box":{"x":1,"y":2,"width":3,"height":4}},{"id":"a","kind":"text","box":{"x":1,"y":2,"width":3,"height":4}}]}}]""")]
    [InlineData("""[{"op":"setSlide","slide":"s1","background":"blue"}]""")]
    [InlineData("""[{"op":"moveSlide","slide":"s1","after":"s1","at":0}]""")]
    public async Task Operations_that_are_not_valid_are_refused(string operations)
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, operations, Fields("a"));

        Assert.Equal(400, (int)result.Status);
        Assert.Equal(0, (await ReadAsync(page, "sync")).GetProperty("revision").GetInt64());
    }

    [Fact]
    public async Task A_handler_can_refuse_a_save()
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, """[{"op":"setSlide","slide":"s1","notes":"reject me"}]""", Fields("a"));

        Assert.Equal((422, "That word isn't allowed."), ((int)result.Status, result.Json.GetProperty("error").GetString()));
    }

    [Fact]
    public async Task A_save_without_the_antiforgery_token_is_refused()
    {
        var page = await OpenAsync();

        var response = await page.PostAsync(Form, [("k.action", "save"), .. Fields("a")], action: true, includeToken: false, operations: Set);

        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal(0, (await ReadAsync(page, "sync")).GetProperty("revision").GetInt64());
    }
}
