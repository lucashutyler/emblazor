namespace Emblazor.BrowserTests;

/// <summary>The engine the suite runs on: <c>EMBLAZOR_BROWSER</c> as chromium (the default), firefox or webkit.</summary>
public static class TestBrowser
{
    public static string Name { get; } = Environment.GetEnvironmentVariable("EMBLAZOR_BROWSER") switch
    {
        null or "" => BrowserType.Chromium,
        var name when name == BrowserType.Chromium || name == BrowserType.Firefox || name == BrowserType.Webkit => name,
        var other => throw new InvalidOperationException($"EMBLAZOR_BROWSER is '{other}'. Use chromium, firefox or webkit."),
    };

    public static bool IsChromium => Name == BrowserType.Chromium;

    /// <summary>Leaves a test out on the other engines, saying why.</summary>
    public static void RequireChromium(string reason) => Assert.SkipUnless(IsChromium, reason);

    /// <summary>Firefox drops the <c>clipboardData</c> a script gives a <c>ClipboardEvent</c>, which is how the tests copy and paste.</summary>
    public const string CarryClipboardData = """
        window.ClipboardEvent = class extends ClipboardEvent {
            constructor(type, init) {
                super(type, init);
                if (init?.clipboardData) {
                    Object.defineProperty(this, 'clipboardData', { value: init.clipboardData });
                }
            }
        };
        """;
}
