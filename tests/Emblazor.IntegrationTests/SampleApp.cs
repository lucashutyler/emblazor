using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Emblazor.TestHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

/// <summary>The gallery as the tests' app: with the probe pages, and data of its own for each test.</summary>
public sealed class SampleApp : WebApplicationFactory<Program>
{
    /// <summary>What the running test's requests read and write.</summary>
    public TestData Data => Services.GetRequiredService<TestDataSets>().For(TestContext.Current.Test!.UniqueID);

    /// <summary>A client that keeps cookies (antiforgery, toasts) and doesn't follow redirects.</summary>
    public PageSession Open() => new(CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true }));

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.AddTestHost();

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add(TestDataSets.Header, TestContext.Current.Test!.UniqueID);
    }
}

[CollectionDefinition(nameof(SampleApp))]
public sealed class SampleAppCollection : ICollectionFixture<SampleApp>;

/// <summary>Loads a page, then posts actions to it the way the client runtime does.</summary>
public sealed partial class PageSession(HttpClient client)
{
    private string _html = "";
    private string _path = "/";

    public HttpClient Client => client;

    public string Html => _html;

    public async Task<string> GetAsync(string path)
    {
        _path = path;
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        _html = await response.Content.ReadAsStringAsync();
        return _html;
    }

    public string TokenFor(string formName)
    {
        var form = FormPattern().Matches(_html).FirstOrDefault(m => m.Groups["name"].Value == formName)
            ?? throw new InvalidOperationException($"The page has no form named '{formName}'.");
        return TokenPattern().Match(form.Value).Groups["token"].Value;
    }

    /// <summary>Posts as the client runtime does: with the Emblazor-Action header, expecting JSON.</summary>
    public async Task<ActionResult> ActionAsync(string formName, params (string Name, string Value)[] fields)
    {
        var response = await PostAsync(formName, fields, action: true);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        return new ActionResult(response.StatusCode, JsonDocument.Parse(body).RootElement, body);
    }

    /// <summary>Posts a change set of a document tool, with its operations as a file part as the runtime sends them.</summary>
    public async Task<ActionResult> SaveAsync(string formName, string operations, params (string Name, string Value)[] fields)
    {
        var response = await PostAsync(formName, [("e.action", "save"), .. fields], action: true, operations: operations);
        var body = await response.Content.ReadAsStringAsync();
        return new ActionResult(response.StatusCode, JsonDocument.Parse(body).RootElement, body);
    }

    /// <summary>Posts as a plain form would without JavaScript.</summary>
    public Task<HttpResponseMessage> PlainPostAsync(string formName, params (string Name, string Value)[] fields) =>
        PostAsync(formName, fields, action: false);

    public async Task<HttpResponseMessage> PostAsync(string formName, (string Name, string Value)[] fields, bool action, bool includeToken = true, string? operations = null, bool tamperToken = false)
    {
        var content = new MultipartFormDataContent { { new StringContent(formName), "_handler" } };
        if (includeToken)
        {
            var token = TokenFor(formName);
            if (tamperToken)
            {
                // A character from the middle, where every bit counts.
                var middle = token.Length / 2;
                token = token[..middle] + (token[middle] == 'A' ? 'B' : 'A') + token[(middle + 1)..];
            }

            content.Add(new StringContent(token), "__RequestVerificationToken");
        }

        foreach (var (name, value) in fields)
        {
            content.Add(new StringContent(value), name);
        }

        if (operations is not null)
        {
            content.Add(new StringContent(operations, System.Text.Encoding.UTF8, "application/json"), "e.ops", "blob");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _path) { Content = content };
        if (action)
        {
            request.Headers.Add("Emblazor-Action", "1");
        }

        return await client.SendAsync(request);
    }

    [GeneratedRegex("""<form[^>]*data-e-form="(?<name>[^"]+)".*?</form>|<form[^>]*id="(?<name>[^"]+)-form".*?</form>""", RegexOptions.Singleline)]
    private static partial Regex FormPattern();

    [GeneratedRegex("""name="__RequestVerificationToken" value="(?<token>[^"]+)""")]
    private static partial Regex TokenPattern();
}

public sealed record ActionResult(HttpStatusCode Status, JsonElement Json, string Body)
{
    public bool Ok => Json.GetProperty("ok").GetBoolean();

    public string? Error => Json.TryGetProperty("error", out var error) ? error.GetString() : null;

    public string? Region => Json.TryGetProperty("region", out var region) ? region.GetString() : null;

    public JsonElement Data => Json.GetProperty("data");

    public string[] ErrorsFor(string field) =>
        Json.TryGetProperty("errors", out var errors) && errors.TryGetProperty(field, out var messages)
            ? messages.EnumerateArray().Select(m => m.GetString()!).ToArray()
            : [];
}
