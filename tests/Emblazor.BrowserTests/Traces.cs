using System.Collections.Concurrent;
using System.Reflection;
using Emblazor.BrowserTests;
using Xunit.v3;

[assembly: KeepTraceOnFailure]

namespace Emblazor.BrowserTests;

/// <summary>
/// Closes the contexts a test opened once it has finished: hundreds left open stall Firefox. With
/// <c>EMBLAZOR_TRACE_DIR</c> set, also records a Playwright trace of each and keeps those of failed tests, to be read with
/// <c>playwright.ps1 show-trace</c>.
/// </summary>
public static class Traces
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("EMBLAZOR_TRACE_DIR") is { Length: > 0 } folder ? folder : null;

    private static readonly ConcurrentDictionary<IBrowserContext, (string Test, bool Traced)> Open = new();

    // Contexts of finished tests, waiting to be closed, with the path to save a trace to, or none for a passed test.
    private static readonly ConcurrentQueue<(IBrowserContext Context, bool Traced, string? Path)> Finished = new();

    public static async Task StartAsync(IBrowserContext context)
    {
        await CloseFinishedAsync();
        if (TestContext.Current.Test is not { } test)
        {
            return;
        }

        // Not the performance tests: recording slows the page they're measuring.
        var traced = Folder is not null && TestContext.Current.TestClass?.TestClassSimpleName != nameof(PerformanceTests);
        if (traced)
        {
            await context.Tracing.StartAsync(new() { Snapshots = true, Sources = false });
        }

        Open[context] = (test.UniqueID, traced);
        // A test that closes its own context leaves nothing to stop or save.
        context.Close += (_, _) => Open.TryRemove(context, out _);
    }

    public static async Task CloseFinishedAsync()
    {
        while (Finished.TryDequeue(out var finished))
        {
            if (finished.Traced)
            {
                await finished.Context.Tracing.StopAsync(new() { Path = finished.Path });
            }

            await finished.Context.CloseAsync();
        }
    }

    // Only notes the outcome: xunit calls this synchronously, and blocking here on Playwright hangs the run.
    internal static void Finish(IXunitTest test)
    {
        var failed = TestContext.Current.TestState?.Result == TestResult.Failed;
        var name = string.Concat(test.TestDisplayName.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' ? c : '-'));
        var number = 0;
        foreach (var (context, opened) in Open)
        {
            if (opened.Test == test.UniqueID && Open.TryRemove(context, out _))
            {
                var path = failed && opened.Traced ? Path.Combine(Folder!, $"{name[..Math.Min(name.Length, 150)]}-{opened.Test[..8]}-{++number}.zip") : null;
                Finished.Enqueue((context, opened.Traced, path));
            }
        }
    }
}

[AttributeUsage(AttributeTargets.Assembly)]
public sealed class KeepTraceOnFailureAttribute : BeforeAfterTestAttribute
{
    public override void After(MethodInfo methodUnderTest, IXunitTest test) => Traces.Finish(test);
}
