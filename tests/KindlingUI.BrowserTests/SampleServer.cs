using Microsoft.AspNetCore.Mvc.Testing;

namespace KindlingUI.BrowserTests;

/// <summary>The Default sample app on a real Kestrel port, plus one shared Chromium, for every test in the assembly.</summary>
public sealed class SampleServer : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<IPage, List<string>> _errors = new();
    private IPlaywright? _playwright;

    public IBrowser? Browser { get; private set; }

    public Uri BaseAddress { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        _factory.UseKestrel(0);
        _factory.StartServer();
        BaseAddress = _factory.ClientOptions.BaseAddress;

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            // Lets a machine run the suite on an already-installed Chromium instead of Playwright's pinned build.
            ExecutablePath = Environment.GetEnvironmentVariable("KINDLING_CHROMIUM"),
        });
    }

    public async Task<IPage> OpenAsync(string path)
    {
        var context = await Browser!.NewContextAsync(new() { BaseURL = BaseAddress.ToString() });
        var page = await context.NewPageAsync();
        var errors = new List<string>();
        _errors[page] = errors;
        page.Console += (_, message) =>
        {
            // Non-2xx fetches are logged by the browser itself; validation responses (422) are expected.
            if (message.Type == "error" && !message.Text.StartsWith("Failed to load resource", StringComparison.Ordinal))
            {
                errors.Add(message.Text);
            }
        };
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync(path);
        await page.WaitForFunctionAsync("() => globalThis.__kindling !== undefined");
        await page.EvaluateAsync("() => globalThis.__kindling.ready()");
        return page;
    }

    /// <summary>Script errors and console errors the page has logged so far.</summary>
    public IReadOnlyList<string> ErrorsOn(IPage page) => _errors[page];

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
        await _factory.DisposeAsync();
    }
}

[CollectionDefinition(nameof(SampleServer))]
public sealed class SampleServerCollection : ICollectionFixture<SampleServer>;
