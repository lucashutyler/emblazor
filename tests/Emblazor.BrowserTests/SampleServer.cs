using Emblazor.TestHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.BrowserTests;

/// <summary>The Default sample app with the test host's probe pages on a real Kestrel port, plus one shared browser, for every test in the assembly.</summary>
public class SampleServer : IAsyncLifetime
{
    private SampleFactory? _factory;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<IPage, List<string>> _errors = new();
    private IPlaywright? _playwright;

    public IBrowser? Browser { get; private set; }

    public Uri BaseAddress { get; private set; } = default!;

    /// <summary>Configuration the sample app starts with, over its own.</summary>
    protected virtual IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>();

    /// <summary>The server's clock, for leases that take longer to run out than a test should.</summary>
    public AdjustableTime Time { get; } = new();

    /// <summary>What the running test's pages read and write.</summary>
    public TestData Data => _factory!.Services.GetRequiredService<TestDataSets>().For(TestId);

    private static string TestId => TestContext.Current.Test!.UniqueID;

    public async ValueTask InitializeAsync()
    {
        _factory = new SampleFactory(Settings, Time);
        _factory.UseKestrel(0);
        _factory.StartServer();
        BaseAddress = _factory.ClientOptions.BaseAddress;

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright[TestBrowser.Name].LaunchAsync(new()
        {
            Headless = true,
            // Lets a machine run the suite on an already-installed Chromium instead of Playwright's pinned build.
            ExecutablePath = TestBrowser.IsChromium ? Environment.GetEnvironmentVariable("EMBLAZOR_CHROMIUM") : null,
        });
    }

    /// <summary>Opens a page whose timers and clock stand still until the test moves them on.</summary>
    public async Task<IPage> OpenPausedAsync(string path)
    {
        var page = await OpenAsync(path, fakeClock: true);
        await page.Clock.PauseAtAsync(DateTime.Now.AddMinutes(1));
        return page;
    }

    public Task<IPage> OpenAsync(string path) => OpenAsync(path, fakeClock: false);

    private async Task<IPage> OpenAsync(string path, bool fakeClock)
    {
        var context = await NewContextAsync();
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
        if (fakeClock)
        {
            await page.Clock.InstallAsync();
        }

        await page.GotoReadyAsync(path);
        return page;
    }

    /// <summary>A browser context whose requests see the running test's data. Every context has to come from here.</summary>
    public async Task<IBrowserContext> NewContextAsync(BrowserNewContextOptions? options = null)
    {
        options ??= new();
        options.BaseURL = BaseAddress.ToString();
        options.ExtraHTTPHeaders = new Dictionary<string, string> { [TestDataSets.Header] = TestId };
        var context = await Browser!.NewContextAsync(options);
        if (TestBrowser.Name == BrowserType.Firefox)
        {
            await context.AddInitScriptAsync(TestBrowser.CarryClipboardData);
        }

        await Traces.StartAsync(context);
        return context;
    }

    /// <summary>Script errors and console errors the page has logged so far.</summary>
    public IReadOnlyList<string> ErrorsOn(IPage page) => _errors[page];

    public async ValueTask DisposeAsync()
    {
        await Traces.CloseFinishedAsync();
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    private sealed class SampleFactory(IReadOnlyDictionary<string, string> settings, TimeProvider time) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }

            builder.AddTestHost();
            builder.ConfigureServices(services => services.AddSingleton(time));
        }
    }
}

/// <summary>Real time plus whatever a test has skipped.</summary>
public sealed class AdjustableTime : TimeProvider
{
    private long _skipped;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow().AddTicks(Interlocked.Read(ref _skipped));

    public void Skip(TimeSpan time) => Interlocked.Add(ref _skipped, time.Ticks);
}

/// <summary>The sample app as it's exported to a static host: actions are answered in the browser.</summary>
public sealed class StaticPreviewServer : SampleServer
{
    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string> { ["Gallery:StaticPreview"] = "true" };
}

[CollectionDefinition(nameof(SampleServer))]
public sealed class SampleServerCollection : ICollectionFixture<SampleServer>;

[CollectionDefinition(nameof(StaticPreviewServer))]
public sealed class StaticPreviewServerCollection : ICollectionFixture<StaticPreviewServer>;
