using System.Net;
using System.Text.RegularExpressions;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class AntiforgeryTests(SampleApp app)
{
    public enum Token
    {
        Valid,
        Missing,
        Tampered,
    }

    private sealed record Submission(string Page, string Form, string Effect, params (string Name, string Value)[] Fields);

    private static readonly Dictionary<string, Submission> Submissions = new()
    {
        ["form"] = new("/probe/form", "eform-signup", "Welcome, Ada!", ("Input.Name", "Ada"), ("Input.Email", "ada@example.com")),
        ["button"] = new("/probe", "ebutton-hello", "Hello from the server"),
        ["chip"] = new("/probe/overlays", "echip-design", "Removed Design"),
        ["standalone field"] = new("/probe/inputs", "eswitch-active", "Saved active", ("active", "true")),
        ["grid row action"] = new("/probe/grid", "egrid-people", "Deleted.", ("e.action", "row"), ("e.name", "delete"), ("e.key", "33"), ("e.confirmed", "true")),
        ["grid selection"] = new("/probe/grid", "egrid-people", "2 selected", ("e.action", "select"), ("e.selected", "1"), ("e.selected", "2")),
        ["tree selection"] = new("/probe/tree", "etree-single", "Selected:", ("e.action", "select"), ("e.selected", "1")),
        ["stepper"] = new("/components/stepper?hire.step=confirm", "eform-hire-confirm", "missing or invalid"),
    };

    public static TheoryData<string, Token, bool> Cases()
    {
        var cases = new TheoryData<string, Token, bool>();
        foreach (var name in Submissions.Keys)
        {
            foreach (var token in Enum.GetValues<Token>())
            {
                cases.Add(name, token, true);
                cases.Add(name, token, false);
            }
        }

        return cases;
    }

    // The valid token is the control: it shows that the same post does reach the handler.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task A_handler_runs_only_for_a_post_with_a_valid_token(string name, Token token, bool javascript)
    {
        var submission = Submissions[name];
        var session = app.Open();
        await session.GetAsync(submission.Page);

        var response = await session.PostAsync(submission.Form, submission.Fields, action: javascript,
            includeToken: token != Token.Missing, tamperToken: token == Token.Tampered);
        var answer = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var next = await session.GetAsync(submission.Page);

        // Demo pages show their own source, which can contain the message a handler produces.
        var shown = Regex.Replace(answer + next, "<pre[^>]*><code>.*?</code></pre>", "", RegexOptions.Singleline);

        if (token == Token.Valid)
        {
            Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(submission.Effect, shown);
        }
        else
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.DoesNotContain(submission.Effect, shown);
        }
    }
}
