using System.Collections.Concurrent;
using System.Reflection;
using Emblazor.BrowserTests;
using Xunit.v3;

[assembly: KeepTraceOnFailure]

namespace Emblazor.BrowserTests;

/// <summary>
/// With <c>EMBLAZOR_TRACE_DIR</c> set, records a Playwright trace of each page a test opens and keeps those of failed
/// tests, to be read with <c>playwright.ps1 show-trace</c>.
/// </summary>
public static class Traces
{
    private static readonly string? Folder = Environment.GetEnvironmentVariable("EMBLAZOR_TRACE_DIR") is { Length: > 0 } folder ? folder : null;

    private static readonly ConcurrentDictionary<IBrowserContext, string> Recording = new();

    // Traces of finished tests, waiting to be stopped with the path to save to, or none for a passed test.
    private static readonly ConcurrentQueue<(IBrowserContext Context, string? Path)> Finished = new();

    public static async Task StartAsync(IBrowserContext context)
    {
        // Not the performance tests: recording slows the page they're measuring.
        if (Folder is null || TestContext.Current.Test is not { } test || TestContext.Current.TestClass?.TestClassSimpleName == nameof(PerformanceTests))
        {
            return;
        }

        await StopFinishedAsync();
        await context.Tracing.StartAsync(new() { Snapshots = true, Sources = false });
        Recording[context] = test.UniqueID;
    }

    public static async Task StopFinishedAsync()
    {
        while (Finished.TryDequeue(out var trace))
        {
            await trace.Context.Tracing.StopAsync(new() { Path = trace.Path });
        }
    }

    // Only notes the outcome: xunit calls this synchronously, and blocking here on Playwright hangs the run.
    internal static void Finish(IXunitTest test)
    {
        var failed = TestContext.Current.TestState?.Result == TestResult.Failed;
        var name = string.Concat(test.TestDisplayName.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' ? c : '-'));
        var number = 0;
        foreach (var (context, id) in Recording)
        {
            if (id == test.UniqueID && Recording.TryRemove(context, out _))
            {
                var path = failed ? Path.Combine(Folder!, $"{name[..Math.Min(name.Length, 150)]}-{id[..8]}-{++number}.zip") : null;
                Finished.Enqueue((context, path));
            }
        }
    }
}

[AttributeUsage(AttributeTargets.Assembly)]
public sealed class KeepTraceOnFailureAttribute : BeforeAfterTestAttribute
{
    public override void After(MethodInfo methodUnderTest, IXunitTest test) => Traces.Finish(test);
}
