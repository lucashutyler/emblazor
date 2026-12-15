using System.Text.Json;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class DocumentActionTests(SampleApp app)
{
    private const string Form = "kdocumenteditor";
    private const string Set = """[{"op":"setBlock","block":{"id":"b2","kind":"paragraph","text":[{"text":"Changed"}]}}]""";

    private readonly string _document = Guid.NewGuid().ToString("N");

    private async Task<PageSession> OpenAsync()
    {
        var page = app.Open();
        await page.GetAsync($"/probe/document?doc={_document}&editor=Ada");
        return page;
    }

    private (string, string)[] Fields(string client, long sequence = 1) =>
        [("k.doc", _document), ("k.client", client), ("k.seq", $"{sequence}"), ("k.since", "0"), ("k.from", "0")];

    private async Task<JsonElement> ReadAsync(PageSession page, string action) =>
        (await page.ActionAsync(Form, ("k.action", action), ("k.doc", _document), ("k.client", "reader"), ("k.since", "0"))).Json.GetProperty("data");

    [Fact]
    public async Task A_save_is_stored_and_read_back_whole()
    {
        var page = await OpenAsync();

        var saved = await page.SaveAsync(Form, Set, Fields("a"));
        var loaded = await ReadAsync(page, "load");

        Assert.True(saved.Ok, saved.Body);
        Assert.Equal(1, loaded.GetProperty("revision").GetInt64());
        Assert.Equal("Changed", loaded.GetProperty("content").GetProperty("blocks")[1].GetProperty("text")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task A_sync_brings_changes_and_who_is_writing_where()
    {
        var page = await OpenAsync();
        await page.SaveAsync(Form, Set[..^1] + """,{"op":"checkout","id":"b3"}]""", Fields("a"));

        var data = await ReadAsync(page, "sync");

        Assert.Equal("setBlock", data.GetProperty("changes")[0].GetProperty("ops")[0].GetProperty("op").GetString());
        Assert.Equal("Ada", data.GetProperty("checkouts")[0].GetProperty("by").GetString());
        Assert.False(data.TryGetProperty("content", out _));
    }

    [Theory]
    [InlineData("""[{"op":"setBlock","block":{"id":"b2","kind":"paragraph","text":[{"text":"x","link":"javascript:alert(1)"}]}}]""")]
    [InlineData("""[{"op":"setBlock","block":{"id":"b2","kind":"image","image":{"source":"data:image/svg+xml,x"}}}]""")]
    [InlineData("""[{"op":"setBlock","block":{"id":"b2","kind":"script","text":[]}}]""")]
    [InlineData("""[{"op":"setBlock","block":{"id":"b2","kind":"heading","level":9}}]""")]
    [InlineData("""[{"op":"setBlock","block":{"id":"b2","kind":"paragraph","html":"<b>"}}]""")]
    [InlineData("""[{"op":"setBlock","block":{"id":"b2","kind":"table","table":{"rows":[[[],[]],[[]]]}}}]""")]
    [InlineData("""[{"op":"insertBlock","at":-1,"block":{"id":"n","kind":"paragraph"}}]""")]
    [InlineData("""[{"op":"moveBlock","id":"b2","after":"b2"}]""")]
    public async Task Operations_that_are_not_valid_are_refused(string operations)
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, operations, Fields("a"));

        Assert.Equal(400, (int)result.Status);
        Assert.Equal(0, (await ReadAsync(page, "sync")).GetProperty("revision").GetInt64());
    }

    [Fact]
    public async Task A_save_for_another_document_is_refused()
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, Set, [("k.doc", "other"), .. Fields("a")[1..]]);

        Assert.Equal(400, (int)result.Status);
    }

    [Fact]
    public async Task A_handler_can_refuse_a_save()
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, Set.Replace("Changed", "reject me", StringComparison.Ordinal), Fields("a"));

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
