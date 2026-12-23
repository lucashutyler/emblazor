using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Emblazor.Sample.Gallery;

/// <summary>
/// The source of demo pages, embedded at build time. A page marks the markup worth showing with
/// <c>@* snippet:name *@ ... @* /snippet *@</c>, and its code-behind is shown whole.
/// </summary>
public static partial class DemoSource
{
    private static readonly ConcurrentDictionary<string, string?> Files = new(StringComparer.Ordinal);

    public static string? Snippet(Type page, string name)
    {
        var source = File($"{page.Name}.razor");
        if (source is null)
        {
            return null;
        }

        var match = Regex.Match(source, $@"@\*\s*snippet:{Regex.Escape(name)}\s*\*@\r?\n(?<body>.*?)\r?\n[ \t]*@\*\s*/snippet\s*\*@", RegexOptions.Singleline);
        return match.Success ? Dedent(match.Groups["body"].Value) : null;
    }

    public static string? CodeBehind(Type page) => File($"{page.Name}.razor.cs")?.Replace("\r\n", "\n").TrimEnd();

    private static string? File(string fileName) => Files.GetOrAdd(fileName, static name =>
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
