using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace KindlingUI.Sample.Gallery;

/// <summary>
/// The Razor source of demo pages, embedded at build time. A page marks the markup worth showing with
/// <c>@* snippet:name *@ ... @* /snippet *@</c>.
/// </summary>
public static partial class DemoSource
{
    private static readonly ConcurrentDictionary<string, string?> Files = new(StringComparer.Ordinal);

    public static string? Snippet(Type page, string name)
    {
        var source = File(page);
        if (source is null)
        {
            return null;
        }

        var match = Regex.Match(source, $@"@\*\s*snippet:{Regex.Escape(name)}\s*\*@\r?\n(?<body>.*?)\r?\n[ \t]*@\*\s*/snippet\s*\*@", RegexOptions.Singleline);
        return match.Success ? Dedent(match.Groups["body"].Value) : null;
    }

    public static string? File(Type page) => Files.GetOrAdd(page.Name, static name =>
    {
        using var stream = typeof(DemoSource).Assembly.GetManifestResourceStream($"demo:{name}");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    private static string Dedent(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var indent = lines.Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
        return string.Join('\n', lines.Select(l => l.Length >= indent ? l[indent..] : l.TrimStart())).Trim('\n');
    }
}
