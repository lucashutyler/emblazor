using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Emblazor.Sample.Gallery;
using Microsoft.AspNetCore.Components;

namespace Emblazor.IntegrationTests;

/// <summary>
/// docs/components is written from the gallery: each demo's description, markup and parameter tables. Run the tests
/// with EMBLAZOR_UPDATE_DOCS=1 to rewrite it after changing a demo or a parameter.
/// </summary>
[Collection(nameof(SampleApp))]
public sealed partial class ComponentReferenceTests(SampleApp app)
{
    private const string Gallery = "https://lucashutyler.github.io/emblazor";
    private const string Source = "https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos";

    [Fact]
    public async Task The_component_reference_matches_the_gallery()
    {
        var folder = Path.Combine(RepositoryRoot(), "docs", "components");
        var pages = await PagesAsync();

        if (Environment.GetEnvironmentVariable("EMBLAZOR_UPDATE_DOCS") == "1")
        {
            foreach (var stale in Directory.GetFiles(folder, "*.md"))
            {
                File.Delete(stale);
            }

            foreach (var (name, content) in pages)
            {
                File.WriteAllText(Path.Combine(folder, name), content);
            }
        }

        Assert.Equal(pages.Keys.Order(StringComparer.Ordinal), Directory.GetFiles(folder, "*.md").Select(Path.GetFileName).Order(StringComparer.Ordinal));
        foreach (var (name, content) in pages)
        {
            var committed = File.ReadAllText(Path.Combine(folder, name)).ReplaceLineEndings("\n");
            Assert.True(content == committed, $"docs/components/{name} is stale. Run the tests with EMBLAZOR_UPDATE_DOCS=1.");
        }
    }

    [Fact]
    public async Task The_component_reference_covers_every_public_component()
    {
        var reference = string.Concat((await PagesAsync()).Values);

        var missing = typeof(EButton).Assembly.GetExportedTypes()
            .Where(type => typeof(IComponent).IsAssignableFrom(type) && !type.IsAbstract)
            .Select(type => type.Name.Split('`')[0])
            .Where(name => name != nameof(EThemeProvider) && !reference.Contains($"\n## {name} parameters\n", StringComparison.Ordinal));

        Assert.Empty(missing);
    }

    private async Task<Dictionary<string, string>> PagesAsync()
    {
        var session = app.Open();
        var pages = new Dictionary<string, string>(StringComparer.Ordinal);
        var index = new StringBuilder("# Component reference\n\nWritten from the [live gallery](").Append(Gallery)
            .Append("/). Theming, and `EThemeProvider`, are in the [theming guide](../theming.md).\n");
        DemoCategory? category = null;

        foreach (var entry in DemoCatalog.All)
        {
            var file = entry.Route.Split('/')[^1] + ".md";
            if (category != entry.Demo.Category)
            {
                category = entry.Demo.Category;
                index.Append($"\n## {category}\n\n");
            }

            index.Append($"- [{entry.Demo.Title}]({file})\n");
            pages[file] = Page(entry, await session.GetAsync(entry.Route));
        }

        pages["README.md"] = index.ToString();
        return pages;
    }

    private static string Page(DemoEntry entry, string html)
    {
        var page = new StringBuilder($"# {entry.Demo.Title}\n\n{entry.Demo.Description}\n\n")
            .Append($"[Try it in the gallery]({Gallery}{entry.Route}) · [Demo source]({Source}/{entry.Page.Name}.razor)\n");

        var shown = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match section in DemoSection().Matches(html))
        {
            page.Append($"\n## {Text(section.Groups["title"].Value)}\n");
            if (section.Groups["description"].Success)
            {
                page.Append($"\n{Text(section.Groups["description"].Value)}\n");
            }

            var code = WebUtility.HtmlDecode(section.Groups["code"].Value).ReplaceLineEndings("\n");
            if (shown.Add(code))
            {
                page.Append($"\n```razor\n{code}\n```\n");
            }
        }

        foreach (Match table in ApiTable().Matches(html))
        {
            page.Append($"\n## {Text(table.Groups["title"].Value)}\n\n| Name | Type | Default | Description |\n|---|---|---|---|\n");
            foreach (Match row in Row().Matches(table.Groups["body"].Value))
            {
                var cells = Cell().Matches(row.Groups[1].Value).Select(cell => cell.Groups[1].Value).ToList();
                var required = cells[0].Contains("demo-api__required", StringComparison.Ordinal);
                var name = Code().Match(cells[0]).Groups[1].Value;
                page.Append($"| `{Text(name)}`{(required ? " (required)" : "")} | {CodeCell(cells[1])} | {CodeCell(cells[2])} | {Escape(Text(cells[3]))} |\n");
            }
        }

        return page.ToString();
    }

    private static string CodeCell(string cell) =>
        Code().Match(cell) is { Success: true } code ? $"`{Text(code.Groups[1].Value).Replace("|", "\\|")}`" : "";

    private static string Text(string html) => WebUtility.HtmlDecode(Tags().Replace(html, "")).Trim();

    private static string Escape(string text) => text.Replace("|", "\\|").Replace("<", "&lt;");

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Emblazor.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The tests aren't running inside the repository.");
    }

    [GeneratedRegex("""<section class="demo-section" id=.*?class="demo-section__anchor">(?<title>.*?)</a></h2>(?:\s*<p class="demo-section__description">(?<description>.*?)</p>)?.*?<pre tabindex="0"><code>(?<code>.*?)</code></pre>""", RegexOptions.Singleline)]
    private static partial Regex DemoSection();

    [GeneratedRegex("""<section class="demo-section demo-api".*?<h2 class="demo-section__title">(?<title>.*?)</h2>.*?<tbody>(?<body>.*?)</tbody>""", RegexOptions.Singleline)]
    private static partial Regex ApiTable();

    [GeneratedRegex("<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline)]
    private static partial Regex Row();

    [GeneratedRegex("<td[^>]*>(.*?)</td>", RegexOptions.Singleline)]
    private static partial Regex Cell();

    [GeneratedRegex("<code[^>]*>(.*?)</code>", RegexOptions.Singleline)]
    private static partial Regex Code();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
