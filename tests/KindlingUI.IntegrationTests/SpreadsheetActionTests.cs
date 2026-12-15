using System.Net;
using System.Text.Json;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class SpreadsheetActionTests(SampleApp app)
{
    private const string Form = "kspreadsheet";
    private const string Set = """[{"op":"cells","sheet":"s1","cells":[["r1","c2",99]]}]""";

    private readonly string _document = Guid.NewGuid().ToString("N");

    private async Task<PageSession> OpenAsync(string editor = "Ada")
    {
        var page = app.Open();
        await page.GetAsync($"/probe/spreadsheet?doc={_document}&editor={editor}");
        return page;
    }

    private (string, string)[] Fields(string client, long sequence = 1, long since = 0, params (string, string)[] more) =>
        [("k.doc", _document), ("k.client", client), ("k.seq", $"{sequence}"), ("k.since", $"{since}"), ("k.from", $"{since}"), .. more];

    private Task<ActionResult> ReadAsync(PageSession page, string action, params (string, string)[] fields) =>
        page.ActionAsync(Form, [("k.action", action), ("k.doc", _document), ("k.client", "reader"), ("k.since", "0"), .. fields]);

    [Fact]
    public async Task A_save_is_stored_and_answered_with_the_revision()
    {
        var page = await OpenAsync();

        var saved = await page.SaveAsync(Form, Set, Fields("a"));
        var read = await ReadAsync(page, "range", ("k.sheet", "s1"), ("k.top", "0"), ("k.count", "1"));

        Assert.True(saved.Ok, saved.Body);
        Assert.Equal(1, saved.Json.GetProperty("data").GetProperty("revision").GetInt64());
        Assert.Equal(99, read.Json.GetProperty("data").GetProperty("rows")[0].GetProperty("cells").GetProperty("c2").GetDouble());
    }

    [Fact]
    public async Task The_same_save_sent_twice_counts_once()
    {
        var page = await OpenAsync();
        const string insert = """[{"op":"insertRows","sheet":"s1","at":0,"rows":["n1"]}]""";

        await page.SaveAsync(Form, insert, Fields("a"));
        var again = await page.SaveAsync(Form, insert, Fields("a"));
        var read = await ReadAsync(page, "range", ("k.sheet", "s1"), ("k.top", "0"), ("k.count", "1"));

        Assert.True(again.Ok, again.Body);
        Assert.Equal(21, read.Json.GetProperty("data").GetProperty("rowCount").GetInt64());
    }

    [Fact]
    public async Task A_sync_brings_what_another_tab_saved_and_who_has_what_open()
    {
        var page = await OpenAsync();
        await page.SaveAsync(Form, """[{"op":"cells","sheet":"s1","cells":[["r1","c2",99]]},{"op":"checkout","sheet":"s1","row":"r2","column":"c1"}]""", Fields("a"));

        var data = (await ReadAsync(page, "sync")).Json.GetProperty("data");

        Assert.Equal(1, data.GetProperty("changes").GetArrayLength());
        var checkOut = data.GetProperty("checkouts")[0];
        Assert.Equal(("s1/r2/c1", "Ada"), (checkOut.GetProperty("target").GetString(), checkOut.GetProperty("by").GetString()));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""[{"op":"explode","sheet":"s1"}]""")]
    [InlineData("""[{"op":"cells","sheet":"../s1","cells":[["r1","c2",1]]}]""")]
    [InlineData("""[{"op":"cells","sheet":"s1","cells":[["r1","c2",{"v":1,"s":{"color":"url(//evil)"}}]]}]""")]
    [InlineData("""[{"op":"cells","sheet":"s1","cells":[["r1","c2",{"v":1,"unknown":true}]]}]""")]
    public async Task Operations_that_are_not_valid_are_refused(string operations)
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, operations, Fields("a"));
        var read = await ReadAsync(page, "sync");

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Equal(0, read.Json.GetProperty("data").GetProperty("revision").GetInt64());
    }

    [Theory]
    [InlineData("range", "k.top", "-1")]
    [InlineData("range", "k.count", "many")]
    [InlineData("range", "k.sheet", "<s1>")]
    [InlineData("explode", "k.top", "0")]
    public async Task Reads_that_are_not_valid_are_refused(string action, string field, string value)
    {
        var page = await OpenAsync();
        var fields = new Dictionary<string, string> { ["k.sheet"] = "s1", ["k.top"] = "0", ["k.count"] = "1", [field] = value };

        var result = await ReadAsync(page, action, [.. fields.Select(f => (f.Key, f.Value))]);

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
    }

    [Fact]
    public async Task A_save_for_another_document_or_without_a_token_changes_nothing()
    {
        var page = await OpenAsync();

        var elsewhere = await page.SaveAsync(Form, Set, [.. Fields("a")[1..], ("k.doc", "another")]);
        var forged = await page.PostAsync(Form, [("k.action", "save"), .. Fields("a")], action: true, includeToken: false, operations: Set);

        Assert.False(elsewhere.Ok);
        Assert.False(forged.IsSuccessStatusCode);
        Assert.Equal(0, (await ReadAsync(page, "sync")).Json.GetProperty("data").GetProperty("revision").GetInt64());
    }

    [Fact]
    public async Task A_read_only_spreadsheet_ignores_saves()
    {
        var page = app.Open();
        await page.GetAsync("/components/spreadsheet");

        var result = await page.SaveAsync("kspreadsheet-budget-view", Set, [("k.doc", "budget"), .. Fields("a")[1..]]);

        Assert.False(result.Ok);
        Assert.Contains("read-only", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_consumers_rejection_reaches_the_browser()
    {
        var page = await OpenAsync();

        var result = await page.SaveAsync(Form, """[{"op":"cells","sheet":"s1","cells":[["r1","c1","reject me"]]}]""", Fields("a"));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "That word isn't allowed."), (result.Status, result.Error));
    }

    [Fact]
    public async Task A_million_row_sheet_answers_ranges_totals_and_edits_anywhere()
    {
        var page = app.Open();
        await page.GetAsync("/components/spreadsheet");
        (string, string)[] common = [("k.doc", "ledger"), ("k.client", "reader"), ("k.since", "0")];

        var saved = await page.SaveAsync("kspreadsheet-ledger", """
            [{"op":"insertRows","sheet":"ledger","after":"r700000","at":700000,"rows":["new1","new2"]},
             {"op":"deleteRows","sheet":"ledger","rows":["r5"]},
             {"op":"cells","sheet":"ledger","cells":[["new1","c4",1000000]]}]
            """, [.. common, ("k.seq", "1"), ("k.from", "0")]);
        var range = await page.ActionAsync("kspreadsheet-ledger", [("k.action", "range"), .. common, ("k.sheet", "ledger"), ("k.top", "699997"), ("k.count", "5")]);
        var total = await page.ActionAsync("kspreadsheet-ledger", [("k.action", "aggregate"), .. common, ("k.sheet", "ledger"), ("k.first", "r1"), ("k.last", "r1000000"), ("k.columns", "c4")]);
        var repeated = await page.ActionAsync("kspreadsheet-ledger", [("k.action", "aggregate"), .. common, ("k.sheet", "ledger"), ("k.first", "r1"), ("k.last", "r2"), ("k.columns", "c4 c4")]);
        var unknown = await page.ActionAsync("kspreadsheet-ledger", [("k.action", "aggregate"), .. common, ("k.sheet", "ledger"), ("k.first", "r1"), ("k.last", "r2"), ("k.columns", "nope")]);

        Assert.True(saved.Ok, saved.Body);
        Assert.Equal(["r699999", "r700000", "new1", "new2", "r700001"], range.Json.GetProperty("data").GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("id").GetString()));
        Assert.Equal(1000000d, total.Json.GetProperty("data").GetProperty("aggregate").GetProperty("max").GetDouble());
        Assert.Equal(999999, total.Json.GetProperty("data").GetProperty("aggregate").GetProperty("count").GetInt64());
        Assert.False(repeated.Ok, repeated.Body);
        Assert.False(unknown.Json.GetProperty("data").TryGetProperty("aggregate", out _), unknown.Body);
    }
}
