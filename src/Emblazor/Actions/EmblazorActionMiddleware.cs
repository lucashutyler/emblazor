using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Emblazor.Actions;

/// <summary>
/// For requests posted by the client runtime, runs the page as usual (so Blazor routes the POST to the
/// named form handler) but discards the page HTML and writes the compact action result instead. For a region
/// query, a GET of the page for new URL state, it returns only the one component's HTML.
/// </summary>
internal sealed class EmblazorActionMiddleware(RequestDelegate next, ILogger<EmblazorActionMiddleware> logger)
{
    public const string HeaderName = "Emblazor-Action";
    public const string RegionHeaderName = "Emblazor-Region";

    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // Responses are application/json and never embedded in HTML, so markup in regions needn't be escaped.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static bool IsActionRequest(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) && request.Headers.ContainsKey(HeaderName);

    public static bool IsRegionQuery(HttpRequest request) =>
        HttpMethods.IsGet(request.Method) && request.Headers.ContainsKey(RegionHeaderName);

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsRegionQuery(context.Request))
        {
            await QueryRegionAsync(context);
            return;
        }

        if (!IsActionRequest(context.Request))
        {
            await next(context);
            return;
        }

        var request = context.RequestServices.GetRequiredService<EmblazorRequest>();
        var toasts = context.RequestServices.GetRequiredService<EmblazorToasts>();
        request.IsAction = true;

        using var page = new MemoryStream();
        try
        {
            await RenderIntoAsync(context, page);
        }
        catch (Exception ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Unhandled exception while processing an Emblazor action for {Path}.", ForLog(context.Request.Path));
            ActionErrors.Trace(ex);
            request.SetResult(ActionResponse.Failure(StatusCodes.Status500InternalServerError, request.Strings.ServerError));
        }

        var result = Resolve(context, request, page);
        if (result.Redirect is not null)
        {
            // The page the client navigates to replaces the toast region, so the toasts go with that page.
            toasts.CarryInCookie(context);
        }
        else if (toasts.Pending.Count > 0)
        {
            result = result with { Toasts = toasts.Pending };
        }

        await WriteAsync(context.Response, result);
    }

    // A pager outside the list it pages asks for both; more than a handful means something else is going on.
    private const int MaxRegions = 8;

    private async Task QueryRegionAsync(HttpContext context)
    {
        var targets = context.Request.Headers[RegionHeaderName].ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        context.Response.Headers.Vary = RegionHeaderName;
        if (targets.Count is 0 or > MaxRegions || !targets.All(EmblazorRequest.IsValidId))
        {
            await WriteAsync(context.Response, ActionResponse.Failure(StatusCodes.Status400BadRequest, $"The requested regions must be up to {MaxRegions} component ids, separated by spaces."));
            return;
        }

        context.RequestServices.GetRequiredService<EmblazorRequest>().RegionQueries = targets;
        using var page = new MemoryStream();
        try
        {
            await RenderIntoAsync(context, page);
        }
        catch (Exception ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Unhandled exception while rendering the {Regions} regions of {Path}.", ForLog(string.Join(' ', targets)), ForLog(context.Request.Path));
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        }

        await WriteAsync(context.Response, ResolveRegions(context.Response, page, targets));
    }

    /// <summary>Runs the rest of the pipeline with its response going to <paramref name="page"/>, as plain text.</summary>
    private async Task RenderIntoAsync(HttpContext context, MemoryStream page)
    {
        var originalBody = context.Response.Body;
        var acceptEncoding = context.Request.Headers.AcceptEncoding;
        context.Response.Body = page;
        // An app's response compression runs inside this middleware and would compress HTML that is read here and
        // label the JSON written in its place as compressed.
        context.Request.Headers.AcceptEncoding = default;
        try
        {
            await next(context);
        }
        finally
        {
            context.Request.Headers.AcceptEncoding = acceptEncoding;
            context.Response.Body = originalBody;
        }
    }

    private ActionResponse ResolveRegions(HttpResponse response, MemoryStream page, IReadOnlySet<string> targets)
    {
        var location = response.Headers.Location.ToString();
        if (response.StatusCode is >= 300 and < 400 && location.Length > 0)
        {
            return ActionResponse.Success() with { Redirect = location };
        }

        if (response.StatusCode >= 400)
        {
            return ActionResponse.Failure(response.StatusCode, response.HttpContext.RequestServices.GetRequiredService<EmblazorRequest>().Strings.LoadError);
        }

        var html = RegionMarkers.Html(page);
        var regions = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var target in targets)
        {
            if (RegionMarkers.Extract(html, RegionMarkers.StartOf(target), RegionMarkers.EndOf(target)) is not { } region)
            {
                return ActionResponse.Failure(StatusCodes.Status404NotFound, $"No component with the id '{target}' rendered on this page.");
            }

            regions[target] = region;
        }

        return ActionResponse.Success() with { Regions = regions };
    }

    private ActionResponse Resolve(HttpContext context, EmblazorRequest request, MemoryStream page)
    {
        var response = context.Response;
        var location = response.Headers.Location.ToString();
        if (!request.ReachedHandler && location.Length > 0)
        {
            // An expired sign-in, usually. Reporting it as done would make the client show a lost change as saved.
            // Blazor overwrites the status with a 400 when a page redirects before rendering the form it was posted to.
            return ActionResponse.Failure(StatusCodes.Status401Unauthorized, request.Strings.ServerError, ActionCodes.Redirected) with { Redirect = location };
        }

        if (response.StatusCode is >= 300 and < 400 && location.Length > 0)
        {
            return (request.Result ?? ActionResponse.Success()) with { Redirect = location, Ok = true, Error = null, StatusCode = StatusCodes.Status200OK };
        }

        if (response.StatusCode >= 500 && request.Result is not { Ok: false })
        {
            return ActionResponse.Failure(response.StatusCode, request.Strings.ServerError);
        }

        if (request.Result is { } result)
        {
            return result.WantsRegion ? result with { Region = RegionMarkers.Extract(page) } : result;
        }

        if (context.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false, Error: var error })
        {
            // The token is validated by reading the form, so a form over the server's limits fails here too.
            return error?.InnerException is IOException or InvalidDataException
                ? Unreadable(context, request, error.InnerException)
                : ActionResponse.Failure(StatusCodes.Status400BadRequest, request.Strings.AntiforgeryFailed, ActionCodes.Antiforgery);
        }

        var form = context.Features.Get<IFormFeature>()?.Form?["_handler"].ToString();
        if (!request.ReachedHandler && !string.IsNullOrEmpty(form) && !request.HasForm(form))
        {
            return UnknownForm(context, request, EmblazorRequest.IsValidId(form) ? form : "(unrecognized)");
        }

        return response.StatusCode >= 400
            ? ActionResponse.Failure(response.StatusCode, request.Strings.RequestRejected)
            : ActionResponse.Failure(StatusCodes.Status400BadRequest, request.Strings.ActionNotHandled);
    }

    // A path is URL-decoded, so it can hold line breaks that would forge log entries.
    private static string ForLog(string? value) => (value ?? "").Replace("\r", "").Replace("\n", "");

    private ActionResponse Unreadable(HttpContext context, EmblazorRequest request, Exception cause)
    {
        logger.LogWarning(cause, "The Emblazor action posted to {Path} couldn't be read.", ForLog(context.Request.Path));
        var status = cause is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status400BadRequest;
        return ActionResponse.Failure(status, request.Strings.UnreadableRequest);
    }

    private ActionResponse UnknownForm(HttpContext context, EmblazorRequest request, string form)
    {
        logger.LogWarning("No form named '{FormName}' rendered while handling an Emblazor action for {Path}.", ForLog(form), ForLog(context.Request.Path));
        return ActionResponse.Failure(StatusCodes.Status400BadRequest, string.Format(CultureInfo.InvariantCulture, request.Strings.UnknownForm, form));
    }

    private static async Task WriteAsync(HttpResponse response, ActionResponse result)
    {
        response.Headers.Remove("Location");
        response.Headers.ContentLength = null;
        response.StatusCode = result.StatusCode;
        response.ContentType = "application/json; charset=utf-8";
        response.Headers.CacheControl = "no-store";
        await JsonSerializer.SerializeAsync(response.Body, result, JsonOptions);
    }
}

/// <summary>
/// Marks the server-rendered HTML a response may carry: the one region of an action response, or a region query's
/// components by id. The markers are constant comments or carry a component id, which only ever comes from the
/// component itself, so nothing a consumer or client supplies is written outside Razor's encoding.
/// </summary>
internal static class RegionMarkers
{
    public const string Start = "<!--e-region-->";
    public const string End = "<!--/e-region-->";

    public static string StartOf(string id) => $"<!--e-region:{id}-->";

    public static string EndOf(string id) => $"<!--/e-region:{id}-->";

    public static string Html(MemoryStream page) => Encoding.UTF8.GetString(page.GetBuffer(), 0, (int)page.Length);

    public static string? Extract(MemoryStream page) => Extract(Html(page), Start, End);

    public static string? Extract(string html, string startMarker, string endMarker)
    {
        // With streaming rendering the latest render of a region is appended last, so take the last one.
        var start = html.LastIndexOf(startMarker, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += startMarker.Length;
        var end = html.IndexOf(endMarker, start, StringComparison.Ordinal);
        return end < 0 ? null : html[start..end].Trim();
    }
}
