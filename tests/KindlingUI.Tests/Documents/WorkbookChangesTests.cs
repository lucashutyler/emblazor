using System.Globalization;
using KindlingUI.Documents;

namespace KindlingUI.Tests.Documents;

public class WorkbookChangesTests
{
    private readonly TestClock _clock = new();
    private Workbook _workbook = NewWorkbook();

    private static Workbook NewWorkbook()
    {
        var workbook = new Workbook();
        workbook.AddSheet("Budget", [["Rent", 1200], ["Food", 300], ["Total", "=SUM(B1:B2)"]], columns: 3);
        return workbook;
    }

    private SyncAnswer Save(string client, long seq, SheetOperation[] operations, long? since = null, long? from = null, bool guard = false) =>
        Save(out _, client, seq, operations, since, from, guard);

    private SyncAnswer Save(out bool stored, string client, long seq, SheetOperation[] operations, long? since = null, long? from = null, bool guard = false)
    {
        var request = new ChangeRequest(client, seq, since ?? _workbook.Revision, from ?? since ?? _workbook.Revision, guard, client);
        var changes = new WorkbookChanges("doc", operations, request, _clock);
        stored = changes.ApplyTo(_workbook);
        if (stored)
        {
            _workbook = Workbook.Load(_workbook.ToArray());
        }

        return changes.Answer!;
    }

    private static SetCells Set(string row, string column, object? value, int? group = null) =>
        new() { Sheet = "s1", Cells = [new CellEdit(row, column, new SheetCell { Value = value })], Group = group };

    private static CheckOutCell CheckOut(string row, string column) => new() { Sheet = "s1", Row = row, Column = column };

    private object? Value(string row, string column) => Row(row)?.Cells.GetValueOrDefault(column)?.Value;

    private SheetRow? Row(string id) => _workbook.RowsOf("s1").FirstOrDefault(r => r.Id == id);

    private string[] RowIds => _workbook.RowsOf("s1").Select(r => r.Id).ToArray();

    [Fact]
    public void A_change_is_stored_and_raises_the_revision_by_one()
    {
        var answer = Save(out var stored, "a", 1, [Set("r1", "c2", 1300)]);

        Assert.True(stored);
        Assert.Equal(1, answer.Revision);
        Assert.Equal(1300d, Value("r1", "c2"));
    }

    [Fact]
    public void A_repeated_change_set_is_not_applied_over_what_someone_saved_in_between()
    {
        var first = Save("a", 1, [Set("r1", "c2", 1), Set("gone", "c2", 1)]);
        Save("b", 1, [Set("r1", "c2", 2)]);

        var retry = Save(out var stored, "a", 1, [Set("r1", "c2", 1), Set("gone", "c2", 1)], since: 0);

        Assert.False(stored);
        Assert.Equal(2d, Value("r1", "c2"));
        Assert.Equal(first.Revision, retry.Saved);
        Assert.Equal(2, retry.Revision);
        Assert.Equal("deleted", Assert.Single(retry.Dropped!).Why);
        Assert.Equal(2, Assert.Single(retry.Changes!).Revision);
    }

    [Fact]
    public void A_save_returns_other_tabs_changes_but_not_its_own()
    {
        Save("a", 1, [Set("r1", "c2", 1)]);
        Save("b", 1, [Set("r2", "c2", 2)], since: 0);

        var answer = Save("a", 2, [Set("r3", "c1", "x")], since: 0);

        Assert.Equal(2, Assert.Single(answer.Changes!).Revision);
    }

    [Fact]
    public void An_edit_of_a_deleted_row_is_dropped_and_named()
    {
        Save("b", 1, [new DeleteRows { Sheet = "s1", Rows = ["r1"] }]);

        var answer = Save("a", 1, [new SetCells { Sheet = "s1", Cells = [new("r2", "c2", new() { Value = 5 }), new("r1", "c2", new() { Value = 6 })] }]);

        Assert.Equal(5d, Value("r2", "c2"));
        var dropped = Assert.Single(answer.Dropped!);
        Assert.Equal([1], dropped.Items!);
        Assert.Equal("deleted", dropped.Why);
    }

    [Fact]
    public void A_guarded_edit_loses_to_a_newer_one_even_after_the_tab_has_synced()
    {
        Save("b", 1, [Set("r1", "c2", 2)]);

        var answer = Save("a", 1, [Set("r1", "c2", 1), Set("r2", "c2", 1)], since: 1, from: 0, guard: true);

        Assert.Equal(2d, Value("r1", "c2"));
        Assert.Equal(1d, Value("r2", "c2"));
        Assert.Equal("changed", Assert.Single(answer.Dropped!).Why);
    }

    [Fact]
    public void A_guarded_edit_replaces_the_same_tabs_own_earlier_one()
    {
        Save("a", 1, [Set("r1", "c2", 1)]);

        var answer = Save("a", 2, [Set("r1", "c2", 2)], from: 0, guard: true);

        Assert.Empty(answer.Dropped!);
        Assert.Equal(2d, Value("r1", "c2"));
    }

    [Fact]
    public void A_tab_pushed_out_of_the_writer_list_is_treated_as_guarded()
    {
        Save("a", 1, [Set("r1", "c2", 1)]);
        for (var i = 0; i < 32; i++)
        {
            Save($"w{i}", 1, [Set("r1", "c2", 100 + i)]);
        }

        var retry = Save("a", 2, [Set("r1", "c2", 1)], since: 1, from: 1);

        Assert.Equal(131d, Value("r1", "c2"));
        Assert.Equal("changed", Assert.Single(retry.Dropped!).Why);
    }

    [Fact]
    public void Only_one_tab_gets_a_cell_both_open_and_the_other_cannot_change_or_delete_it()
    {
        Save("a", 1, [CheckOut("r1", "c2")]);

        var answer = Save("b", 1, [CheckOut("r1", "c2"), Set("r1", "c2", 9), new DeleteRows { Sheet = "s1", Rows = ["r1"] }, new DeleteColumns { Sheet = "s1", Columns = ["c2"] }, Set("r1", "c1", "ok")]);

        Assert.Equal([0, 1, 2, 3], answer.Dropped!.Select(d => d.Op));
        Assert.All(answer.Dropped!, d => Assert.Equal("checked-out", d.Why));
        Assert.Equal(1200d, Value("r1", "c2"));
        Assert.Equal("ok", Value("r1", "c1"));
        var view = Assert.Single(answer.Checkouts);
        Assert.Equal(("s1/r1/c2", "a", null), (view.Target, view.By, view.Mine));
    }

    [Fact]
    public void A_check_out_without_a_name_survives_storage()
    {
        var request = new ChangeRequest("a", 1, 0, 0, false, EditorName: null);
        new WorkbookChanges("doc", [CheckOut("r1", "c2")], request, _clock).ApplyTo(_workbook);
        _workbook = Workbook.Load(_workbook.ToArray());

        Assert.Null(Assert.Single(Save("b", 1, [Set("r2", "c2", 1)]).Checkouts).By);
    }

    [Fact]
    public void A_check_out_ends_with_its_check_in_or_when_the_lease_runs_out()
    {
        Save("a", 1, [CheckOut("r1", "c2"), CheckOut("r2", "c2")]);
        Save("a", 2, [Set("r1", "c2", 1), new CheckInCell { Sheet = "s1", Row = "r1", Column = "c2" }]);

        Assert.Empty(Save("b", 1, [Set("r1", "c2", 2)]).Dropped!);
        Assert.Single(Save("b", 2, [Set("r2", "c2", 2)]).Dropped!);
        _clock.Advance(TimeSpan.FromSeconds(46));
        Assert.Empty(Save("b", 3, [Set("r2", "c2", 3)]).Dropped!);
        Assert.Equal(3d, Value("r2", "c2"));
    }

    [Fact]
    public void A_group_is_dropped_whole_when_one_part_cannot_apply()
    {
        Save("b", 1, [CheckOut("r2", "c1")]);

        var answer = Save("a", 1, [Set("r1", "c1", null, group: 1), Set("r2", "c1", "Rent", group: 1), Set("r3", "c1", "alone")]);

        Assert.Equal("Rent", Value("r1", "c1"));
        Assert.Equal("alone", Value("r3", "c1"));
        Assert.Equal([(0, "group"), (1, "checked-out")], answer.Dropped!.Select(d => (d.Op, d.Why)));
    }

    [Fact]
    public void A_group_can_fill_rows_it_creates()
    {
        var answer = Save("a", 1, [new InsertRows { Sheet = "s1", After = "r1", Rows = ["n1"], Group = 1 }, Set("n1", "c1", "New", group: 1)]);

        Assert.Empty(answer.Dropped!);
        Assert.Equal(["r1", "n1", "r2", "r3"], RowIds);
        Assert.Equal("New", Value("n1", "c1"));
    }

    [Fact]
    public void Rows_go_below_their_anchor_wherever_it_is_now_and_the_log_says_where()
    {
        Save("b", 1, [new InsertRows { Sheet = "s1", After = null, Rows = ["top"] }]);
        Save("a", 1, [new InsertRows { Sheet = "s1", After = "r2", At = 2, Rows = ["n1", "n2"] }]);
        Save("a", 2, [new InsertRows { Sheet = "s1", After = "gone", At = 1, Rows = ["n3"] }]);

        Assert.Equal(["top", "n3", "r1", "r2", "n1", "n2", "r3"], RowIds);
        var log = Save("c", 1, [Set("r1", "c1", "x")], since: 1).Changes!;
        Assert.Equal([3, 1], log.Select(c => c.Ops!.Value[0].GetProperty("at").GetInt64()));
    }

    [Fact]
    public void Deleted_rows_shift_the_ones_below_and_the_log_says_where_they_were()
    {
        Save("a", 1, [new DeleteRows { Sheet = "s1", Rows = ["r1", "r2"] }, new InsertRows { Sheet = "s1", After = "r3", Rows = ["n1"] }]);

        Assert.Equal(["r3", "n1"], RowIds);
        var ops = Assert.Single(Save("b", 1, [Set("r3", "c1", "x")], since: 0).Changes!).Ops!.Value;
        Assert.Equal([0, 1], ops[0].GetProperty("at").EnumerateArray().Select(e => e.GetInt64()));
        Assert.Equal(1, ops[1].GetProperty("at").GetInt64());
    }

    [Fact]
    public void Inserting_the_same_row_twice_changes_nothing()
    {
        Save("a", 1, [new InsertRows { Sheet = "s1", After = "r1", Rows = ["n1"] }]);
        Save("a", 2, [new InsertRows { Sheet = "s1", After = "r3", Rows = ["n1"] }]);

        Assert.Equal(["r1", "n1", "r2", "r3"], RowIds);
    }

    [Fact]
    public void A_late_formula_result_does_not_replace_what_was_typed_since()
    {
        var formula = Row("r3")!.Cells["c2"].Formula!;
        SetResults Result(double value) => new() { Sheet = "s1", Cells = [new CellEdit("r3", "c2", new SheetCell { Formula = formula, Value = value })] };

        Save("a", 1, [Result(1500)]);
        Assert.Equal(1500d, Value("r3", "c2"));
        Save("b", 1, [Set("r3", "c2", 7)]);
        var answer = Save("a", 2, [Result(1600)]);

        Assert.Equal(7d, Value("r3", "c2"));
        Assert.Empty(answer.Dropped!);
    }

    [Fact]
    public void A_new_value_keeps_the_cells_format()
    {
        Save("a", 1, [new FormatCells { Sheet = "s1", Cells = [["r1", "c2"]], Format = new() { Bold = true } }]);
        Save("a", 2, [Set("r1", "c2", 1)]);

        Assert.True(Row("r1")!.Cells["c2"].Format!.Bold);
    }

    [Fact]
    public void Deleting_a_column_removes_its_cells()
    {
        Save("a", 1, [new DeleteColumns { Sheet = "s1", Columns = ["c2"] }]);

        Assert.All(_workbook.RowsOf("s1"), r => Assert.DoesNotContain("c2", r.Cells.Keys));
        Assert.Equal(["c1", "c3"], _workbook.Sheets[0].Columns.Select(c => c.Id));
    }

    [Fact]
    public void The_last_sheet_cannot_be_deleted_and_a_taken_name_gets_a_number()
    {
        Assert.Equal("limit", Assert.Single(Save("a", 1, [new DeleteSheet { Sheet = "s1" }]).Dropped!).Why);
        Save("a", 2, [new InsertSheet { Sheet = "n1", Name = "budget", Columns = ["x1"] }, new DeleteSheet { Sheet = "s1" }]);

        Assert.Equal("budget (2)", Assert.Single(_workbook.Sheets).Name);
    }

    [Fact]
    public void A_large_change_set_is_logged_as_the_sheets_it_touched()
    {
        Save("a", 1, [Set("r1", "c1", new string('x', 20_000)), Set("r2", "c1", new string('x', 20_000)), Set("r3", "c1", new string('x', 30_000))]);

        var change = Assert.Single(Save("b", 1, [Set("r1", "c2", 1)], since: 0).Changes!);
        Assert.Null(change.Ops);
        Assert.Equal("s1", change.Touched!.Value[0].GetString());
    }

    [Fact]
    public void A_tab_behind_the_log_is_told_to_reload()
    {
        for (var i = 1; i <= 502; i++)
        {
            Save("a", i, [Set("r1", "c2", i)]);
        }

        Assert.True(Save("b", 1, [Set("r2", "c2", 1)], since: 1).Reload);
        Assert.Null(Save("c", 1, [Set("r2", "c2", 1)], since: 10).Reload);
    }

    [Fact]
    public void Check_outs_alone_are_not_logged()
    {
        Save("a", 1, [CheckOut("r1", "c1")]);

        Assert.Empty(Save("b", 1, [Set("r2", "c2", 1)], since: 0).Changes!);
        Assert.Equal(2, _workbook.Revision);
    }

    [Fact]
    public void Seeded_formulas_are_stored_by_id()
    {
        Assert.Equal("=SUM({c2.r1}:{c2.r2})", Row("r3")!.Cells["c2"].Formula);
    }

    [Theory]
    [InlineData("""[{"op":"cells","sheet":"s1","cells":[["r1","c1",1]],"extra":1}]""")]
    [InlineData("""[{"op":"explode","sheet":"s1"}]""")]
    [InlineData("""[{"op":"cells","sheet":"s1","cells":[["r1","c1",{"v":{}}]]}]""")]
    [InlineData("""[{"op":"cells","sheet":"s1","cells":[["r1","c1",{"f":"no equals"}]]}]""")]
    [InlineData("""[{"op":"cells","sheet":"s1"}]""")]
    [InlineData("""[{"op":"format","sheet":"s1","cells":[["r1","c1"]],"format":{"color":"red;x"}}]""")]
    public void Operations_a_client_could_not_have_made_are_refused(string json)
    {
        Assert.Throws<BadRequestException>(() => ChangeRequest.ParseOperations<SheetOperation>(System.Text.Encoding.UTF8.GetBytes(json), o => o.IsValid()));
    }

    [Theory]
    [InlineData("=Budget!B1*2", "={s1!c2.r1}*2")]
    [InlineData("=SUM(Budget!B1:B2)+A1", "=SUM({s1!c2.r1}:{c2.r2})+{c1.r1}")]
    [InlineData("=\"Budget!B1\"", "=\"Budget!B1\"")]
    public void A_formula_in_a_new_sheet_can_refer_to_a_sheet_added_before(string formula, string stored)
    {
        var sheet = _workbook.AddSheet("Plan", [[formula], [null, 0]], columns: 2);

        Assert.Equal(stored, _workbook.RowsOf(sheet.Id)[0].Cells["c1"].Formula);
    }

    [Fact]
    public void A_formula_in_a_new_sheet_cannot_refer_to_one_that_is_not_there() =>
        Assert.Contains("Nowhere", Assert.Throws<ArgumentException>(() => _workbook.AddSheet("Plan", [["=Nowhere!A1"]])).Message);

    [Fact]
    public void A_group_that_would_leave_no_columns_or_too_many_changes_nothing()
    {
        var none = Save("a", 1, [Set("r1", "c2", 1, group: 1), new DeleteColumns { Sheet = "s1", Columns = ["c1", "c2", "c3"], Group = 1 }]);
        var many = Save("a", 2, [Set("r1", "c2", 1, group: 1), new InsertColumns { Sheet = "s1", Columns = Enumerable.Range(0, Workbook.MaxColumns - 2).Select(i => $"n{i}").ToList(), Group = 1 }]);

        Assert.Equal([DropReasons.Group, DropReasons.Limit], none.Dropped!.Select(d => d.Why));
        Assert.Equal([DropReasons.Group, DropReasons.Limit], many.Dropped!.Select(d => d.Why));
        Assert.Equal(1200d, Value("r1", "c2"));
    }

    [Theory]
    [InlineData("""[{"op":"cells","sheet":"s1","cells":[null]}]""")]
    [InlineData("""[{"op":"results","sheet":"s1","cells":[null]}]""")]
    [InlineData("""[{"op":"format","sheet":"s1","cells":[["r1","c1"]],"format":{"align":"center, right"}}]""")]
    public void Malformed_operations_are_refused_rather_than_failing(string json) =>
        Assert.Throws<BadRequestException>(() => ChangeRequest.ParseOperations<SheetOperation>(System.Text.Encoding.UTF8.GetBytes(json), o => o.IsValid()));

    [Fact]
    public void A_date_outside_a_calendar_is_still_shown()
    {
        var cell = new SheetCell { Value = 80000d, Format = new() { Number = SheetNumberFormat.Date } };
        // Which calendar Saudi Arabia defaults to depends on the platform's culture data.
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("ar-SA").Clone();
        culture.DateTimeFormat.Calendar = new UmAlQuraCalendar();

        Assert.Equal("01/11/2119", SheetCellText.Format(cell, culture));
    }
}
