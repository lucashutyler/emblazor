using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;

// Exports the running component gallery as static pages for GitHub Pages. The gallery keeps the visitor's theme and
// color mode in cookies set by its switcher links, which a static host can't do, so every page is crawled once per
// combination into its own folder, and the switcher links are rewritten to point between those folders.

const string PreferencesPath = "/gallery/preferences";

if (args.Length != 4 || !args[3].StartsWith('/') || !args[3].EndsWith('/'))
{
    Console.Error.WriteLine("Usage: Emblazor.StaticSite <gallery-url> <publish-dir> <output-dir> </base-path/>");
    return 1;
}

var server = new Uri(args[0]);
var publishDirectory = args[1];
var outputDirectory = args[2];
var basePath = args[3];

var assetRoutes = CopyStaticAssets();
await WaitForServerAsync();

using var anonymous = NewClient();
var home = await GetPageAsync(anonymous, "/") ?? throw new InvalidOperationException("The gallery's home page didn't render.");
var root = new Variant(CurrentSwitcherValue(home, "theme"), CurrentSwitcherValue(home, "mode"));

foreach (var theme in SwitcherValues(home, "theme"))
{
    foreach (var mode in SwitcherValues(home, "mode"))
    {
        await ExportVariantAsync(new Variant(theme, mode));
    }
}

var notFound = await GetPageAsync(anonymous, "/not-found") ?? throw new InvalidOperationException("The gallery's not-found page didn't render.");
File.WriteAllText(Path.Combine(outputDirectory, "404.html"), Rewrite(notFound, root));
File.WriteAllText(Path.Combine(outputDirectory, ".nojekyll"), "");
return 0;

HashSet<string> CopyStaticAssets()
{
    var manifest = Directory.GetFiles(publishDirectory, "*.staticwebassets.endpoints.json").Single();
    using var endpoints = JsonDocument.Parse(File.ReadAllText(manifest));
    var routes = new HashSet<string>(StringComparer.Ordinal);
    foreach (var endpoint in endpoints.RootElement.GetProperty("Endpoints").EnumerateArray())
    {
        var route = endpoint.GetProperty("Route").GetString()!;
        routes.Add(route);
        var isCompressedVariant = endpoint.GetProperty("Selectors").GetArrayLength() > 0 || route.EndsWith(".gz") || route.EndsWith(".br");
        if (isCompressedVariant)
        {
            continue;
        }

        var target = Path.Combine(outputDirectory, route);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(Path.Combine(publishDirectory, "wwwroot", endpoint.GetProperty("AssetFile").GetString()!), target, overwrite: true);
    }

    return routes;
}

async Task WaitForServerAsync()
{
    using var client = NewClient();
    for (var attempt = 0; attempt < 120; attempt++)
    {
        try
        {
            using var response = await client.GetAsync("/");
            return;
        }
        catch (HttpRequestException)
        {
            await Task.Delay(500);
        }
    }

    throw new TimeoutException($"The gallery didn't start at {server}.");
}

async Task ExportVariantAsync(Variant variant)
{
    using var client = NewClient();
    (await client.GetAsync($"{PreferencesPath}?theme={variant.Theme}&mode={variant.Mode}")).Dispose();

    var pending = new Queue<string>(["/"]);
    var seen = new HashSet<string>(["/"], StringComparer.Ordinal);
    var saved = new List<string>();
    while (pending.TryDequeue(out var path))
    {
        if (await GetPageAsync(client, path) is not { } html)
        {
            continue;
        }

        if (path == "/" && new Variant(CurrentSwitcherValue(html, "theme"), CurrentSwitcherValue(html, "mode")) != variant)
        {
            throw new InvalidOperationException($"The gallery didn't switch to the {variant.Theme} theme in {variant.Mode} mode.");
        }

        foreach (Match link in Patterns.SitePath().Matches(html))
        {
            var linkedPath = link.Groups["url"].Value.Split('?', '#')[0];
            if (!linkedPath.StartsWith("/gallery/", StringComparison.Ordinal) && seen.Add(linkedPath))
            {
                pending.Enqueue(linkedPath);
            }
        }

        WritePage(variant, path, Rewrite(html, variant));
        saved.Add(path);
    }

    // A path such as /components/app-shell is also the folder of /components/app-shell/preview, and a static host may
    // answer it with the folder's index rather than app-shell.html, so the page is written to both.
    foreach (var path in saved.Where(p => p != "/" && saved.Any(other => other.StartsWith(p + "/", StringComparison.Ordinal))))
    {
        File.Copy(PageFile(variant, path), Path.Combine(outputDirectory, FolderPath(variant), path[1..], "index.html"), overwrite: true);
    }

    Console.WriteLine($"{(FolderPath(variant) is "" ? "/" : FolderPath(variant))}: {saved.Count} pages");
}

async Task<string?> GetPageAsync(HttpClient client, string path)
{
    using var response = await client.GetAsync(path);
    if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentType?.MediaType != "text/html")
    {
        Console.Error.WriteLine($"Skipped {path}: {(int)response.StatusCode} {response.Content.Headers.ContentType?.MediaType}");
        return null;
    }

    // Components build their links from the current address, which here is the server being exported.
    var html = (await response.Content.ReadAsStringAsync()).Replace($"=\"{server.GetLeftPart(UriPartial.Authority)}/", "=\"/", StringComparison.Ordinal);
    return RootPageLinks(html);
}

// A base-relative link resolves against <base href>, which every variant shares, so it would lead from bootstrap/ back
// to the root variant. Page links become root-absolute here, to be moved into the variant's folder like the rest;
// assets are shared by every variant and stay as they are.
string RootPageLinks(string html) => Patterns.BaseRelativeLink().Replace(html, link =>
    assetRoutes.Contains(link.Groups["url"].Value.Split('?', '#')[0]) ? link.Value : $"href=\"/{link.Groups["url"].Value}\"");

string Rewrite(string html, Variant variant)
{
    html = Patterns.BaseElement().Replace(html, $"<base href=\"{basePath}\"", 1);
    return Patterns.SitePath().Replace(html, m => $"{m.Groups["attribute"].Value}=\"{StaticUrl(m.Groups["url"].Value, variant)}\"");
}

string StaticUrl(string url, Variant variant)
{
    if (!url.StartsWith(PreferencesPath + "?", StringComparison.Ordinal))
    {
        return basePath + FolderPath(variant) + url[1..];
    }

    var query = HttpUtility.ParseQueryString(WebUtility.HtmlDecode(url[(PreferencesPath.Length + 1)..]));
    var chosen = new Variant(query["theme"] ?? variant.Theme, query["mode"] ?? variant.Mode);
    var returnPath = (query["returnUrl"] ?? "/").Split('?', '#')[0];
    return basePath + FolderPath(chosen) + returnPath.TrimStart('/');
}

void WritePage(Variant variant, string path, string html)
{
    if (html.Contains(server.Authority, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{path} still refers to {server.Authority}, which visitors can't reach.");
    }

    var file = PageFile(variant, path);
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    File.WriteAllText(file, html);
}

string PageFile(Variant variant, string path) =>
    Path.Combine(outputDirectory, FolderPath(variant), path == "/" ? "index.html" : path[1..] + ".html");

// The gallery's default look lives at the site root; bootstrap/, bootstrap-dark/, default-light/ and so on hold the rest.
string FolderPath(Variant variant) =>
    variant == root ? "" : variant.Mode == root.Mode ? $"{variant.Theme}/" : $"{variant.Theme}-{variant.Mode}/";

HttpClient NewClient() =>
    new(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() }) { BaseAddress = server };

static IEnumerable<string> SwitcherValues(string html, string key) =>
    Regex.Matches(html, $"href=\"{PreferencesPath}\\?{key}=([a-z0-9-]+)").Select(m => m.Groups[1].Value).Distinct();

static string CurrentSwitcherValue(string html, string key) =>
    Regex.Match(html, $"href=\"{PreferencesPath}\\?{key}=([a-z0-9-]+)[^\"]*\"[^>]*aria-current=\"true\"") is { Success: true } match
        ? match.Groups[1].Value
        : throw new InvalidOperationException($"The page doesn't mark a current {key}.");

internal sealed record Variant(string Theme, string Mode);

internal static partial class Patterns
{
    [GeneratedRegex("<base href=\"/\"")]
    public static partial Regex BaseElement();

    [GeneratedRegex("(?<!<base )\\b(?<attribute>href|src|action)=\"(?<url>/(?!/)[^\"]*)\"")]
    public static partial Regex SitePath();

    // Not root-absolute, not just a fragment or query, and not a URL with a scheme such as https: or mailto:.
    [GeneratedRegex("(?<![-:])\\bhref=\"(?<url>(?![a-zA-Z][a-zA-Z0-9+.-]*:)[^\"/#?][^\"]*)\"")]
    public static partial Regex BaseRelativeLink();
}
