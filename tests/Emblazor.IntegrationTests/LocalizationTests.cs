using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Emblazor.TestHost;

namespace Emblazor.IntegrationTests;

/// <summary>The test app serving de-DE, with German strings for that culture.</summary>
[Collection(nameof(SampleApp))]
public sealed class LocalizationTests(SampleApp app)
{
    private PageSession OpenGerman()
    {
        var german = app.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Culture", "de-DE");
            builder.ConfigureTestServices(services => services.Configure<EmblazorOptions>(options =>
                options.StringsFor = culture => culture.Name == "de-DE"
                    ? new() { UnknownMenuItem = "Unbekannter Menüpunkt.", UnknownForm = "Formular '{0}' fehlt." }
                    : new()));
        });
        var client = german.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        client.DefaultRequestHeaders.Add(TestDataSets.Header, TestContext.Current.Test!.UniqueID);
        return new PageSession(client);
    }

    [Fact]
    public async Task A_message_written_after_the_page_has_run_is_in_the_requests_language()
    {
        var session = OpenGerman();
        await session.GetAsync("/probe/inputs");

        var response = await session.Client.SendAsync(await UnknownFormPost(session), TestContext.Current.CancellationToken);

        Assert.Contains("Formular 'ebutton-missing' fehlt.", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Posted_numbers_and_dates_are_read_invariantly_under_a_comma_decimal_culture()
    {
        var session = OpenGerman();
        await session.GetAsync("/probe/inputs");

        var accepted = await session.ActionAsync("eform-inputs", Post("1250.5"));
        var rejected = await session.ActionAsync("eform-inputs", Post("1250,5"));

        Assert.True(accepted.Ok, accepted.Body);
        Assert.Contains("budget 1250.5, start 2026-02-01, kickoff 2026-02-02T10:15", accepted.Body);
        Assert.False(rejected.Ok, rejected.Body);
        Assert.NotEmpty(rejected.ErrorsFor("Input.Budget"));

        static (string, string)[] Post(string budget) =>
        [
            ("Input.Seats", "3"), ("Input.Budget", budget), ("Input.Start", "2026-02-01"), ("Input.Kickoff", "2026-02-02T10:15"),
            ("Input.Standup", "08:45"), ("Input.Department", "Design"), ("Input.Size", "M"), ("Input.Terms", "true"), ("Input.Plan", "Team"),
        ];
    }

    private static async Task<HttpRequestMessage> UnknownFormPost(PageSession session)
    {
        var html = await session.GetAsync("/probe/inputs");
        var token = System.Text.RegularExpressions.Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        var request = new HttpRequestMessage(HttpMethod.Post, "/probe/inputs")
        {
            Content = new MultipartFormDataContent { { new StringContent("ebutton-missing"), "_handler" }, { new StringContent(token), "__RequestVerificationToken" } },
        };
        request.Headers.Add("Emblazor-Action", "1");
        return request;
    }
}
