using System.Net;
using System.Text.RegularExpressions;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class GridRowActionPredicateTests(SampleApp app)
{
    private const string Form = "egrid-guarded";

    private async Task<PageSession> OpenAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/grid-lab");
        return session;
    }

    private static string Button(PageSession session, int key, string action) =>
        Regex.Match(Row(session, key), $"""<button[^>]*data-e-row-action="{action}"[^>]*>""").Value;

    private static string Row(PageSession session, int key)
    {
        var grid = session.Html[session.Html.IndexOf("data-e-id=\"egrid-guarded\"", StringComparison.Ordinal)..];
        return Regex.Match(grid, $"""<tr[^>]*data-e-key="{key}".*?</tr>""", RegexOptions.Singleline).Value;
    }

    private static string Ticket(PageSession session, int key, string action) =>
        Regex.Match(Button(session, key, action), """data-e-ticket="([^"]+)""").Groups[1].Value;

    [Fact]
    public async Task Rows_show_hide_and_disable_actions_as_the_predicates_say()
    {
        var session = await OpenAsync();

        Assert.Contains("disabled", Button(session, 1, "raise"));
        Assert.DoesNotContain("disabled", Button(session, 3, "raise"));
        Assert.Empty(Button(session, 2, "drop"));
        Assert.Matches("""<a[^>]*aria-disabled="true"[^>]*>Open</a>""", Row(session, 1));
        Assert.DoesNotContain("/people/1", Row(session, 1));
        Assert.Contains("href=\"/people/3\"", Row(session, 3));
    }

    [Fact]
    public async Task An_offered_action_runs_and_the_refreshed_row_offers_it_again()
    {
        var session = await OpenAsync();
        var salary = app.Data.People.Find(3)!.Salary;

        var result = await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "raise"), ("e.key", "3"), ("e.ticket", Ticket(session, 3, "raise")));

        Assert.True(result.Ok);
        Assert.Equal(salary + 1, app.Data.People.Find(3)!.Salary);
        Assert.Contains("data-e-ticket=", result.Region);
    }

    [Theory]
    [InlineData("1", "3")]
    [InlineData("1", "")]
    [InlineData("1", "forged")]
    public async Task An_action_is_refused_for_a_row_that_disables_it(string key, string ticketFrom)
    {
        var session = await OpenAsync();
        var salary = app.Data.People.Find(1)!.Salary;
        var ticket = ticketFrom == "3" ? Ticket(session, 3, "raise") : ticketFrom;

        var result = await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "raise"), ("e.key", key), ("e.ticket", ticket));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Equal(salary, app.Data.People.Find(1)!.Salary);
    }

    [Fact]
    public async Task A_ticket_for_one_action_does_not_run_another()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "drop"), ("e.key", "3"), ("e.ticket", Ticket(session, 3, "raise")));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
    }

    [Fact]
    public async Task A_plain_form_post_of_a_button_runs_it_and_a_bare_key_does_not()
    {
        var session = await OpenAsync();
        var salary = app.Data.People.Find(3)!.Salary;
        var value = Regex.Match(Button(session, 3, "raise"), "value=\"([^\"]+)\"").Groups[1].Value;

        await session.PlainPostAsync(Form, ("e.row", "raise:1"));
        await session.PlainPostAsync(Form, ("e.row", value));

        Assert.Equal(salary + 1, app.Data.People.Find(3)!.Salary);
    }
}
