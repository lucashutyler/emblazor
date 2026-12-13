using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KindlingUI.Actions;

/// <summary>
/// For requests posted by the client runtime, runs the page as usual (so Blazor routes the POST to the
/// named form handler) but discards the page HTML and writes the compact action result instead. For a region
/// query, a GET of the page for new URL state, it returns only the one component's HTML.
/// </summary>
internal sealed class KindlingActionMiddleware(RequestDelegate next, IOptions<KindlingOptions> options, ILogger<KindlingActionMiddleware> logger)
{
    public const string HeaderName = "Kindling-Action";
    public const string RegionHeaderName = "Kindling-Region";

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

        var request = context.RequestServices.GetRequiredService<KindlingRequest>();
        var toasts = context.RequestServices.GetRequiredService<KindlingToasts>();
        request.IsAction = true;

        var originalBody = context.Response.Body;
        using var page = new MemoryStream();
        context.Response.Body = page;
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Unhandled exception while processing a KindlingUI action for {Path}.", context.Request.Path);
            request.SetResult(ActionResponse.Failure(StatusCodes.Status500InternalServerError, options.Value.Strings.ServerError));
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        var result = Resolve(context.Response, request, page);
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

    private async Task QueryRegionAsync(HttpContext context)
    {
        var target = context.Request.Headers[RegionHeaderName].ToString();
        context.Response.Headers.Vary = RegionHeaderName;
        if (!KindlingRequest.IsValidId(target))
        {
            await WriteAsync(context.Response, ActionResponse.Failure(StatusCodes.Status400BadRequest, "The requested region isn't a component id."));
            return;
        }

        context.RequestServices.GetRequiredService<KindlingRequest>().RegionQuery = target;
        var originalBody = context.Response.Body;
        using var page = new MemoryStream();
        context.Response.Body = page;
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Unhandled exception while rendering the {Region} region of {Path}.", target, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        await WriteAsync(context.Response, ResolveRegion(context.Response, page, target));
    }

    private ActionResponse ResolveRegion(HttpResponse response, MemoryStream page, string target)
    {
        var location = response.Headers.Location.ToString();
        if (response.StatusCode is >= 300 and < 400 && location.Length > 0)
        {
            return ActionResponse.Success() with { Redirect = location };
        }

        if (response.StatusCode >= 400)
        {
            return ActionResponse.Failure(response.StatusCode, options.Value.Strings.LoadError);
        }

        return RegionMarkers.Extract(page) is { } region
            ? ActionResponse.Success() with { Region = region }
            : ActionResponse.Failure(StatusCodes.Status404NotFound, $"No component with the id '{target}' rendered on this page.");
    }

    private ActionResponse Resolve(HttpResponse response, KindlingRequest request, MemoryStream page)
    {
        var location = response.Headers.Location.ToString();
        if (response.StatusCode is >= 300 and < 400 && location.Length > 0)
        {
            return (request.Result ?? ActionResponse.Success()) with { Redirect = location, Ok = true, Error = null, StatusCode = StatusCodes.Status200OK };
        }

        if (response.StatusCode >= 500 && request.Result is not { Ok: false })
        {
            return ActionResponse.Failure(response.StatusCode, options.Value.Strings.ServerError);
        }

        if (request.Result is { } result)
        {
            return result.WantsRegion ? result with { Region = RegionMarkers.Extract(page) } : result;
        }

        if (response.StatusCode == StatusCodes.Status400BadRequest)
        {
            // Blazor answers 400 itself when the antiforgery token or form name doesn't check out.
            return ActionResponse.Failure(response.StatusCode, ActionErrors.AntiforgeryFailed);
        }

        if (response.StatusCode >= 400)
        {
            return ActionResponse.Failure(response.StatusCode, "The server rejected the request.");
        }

        return ActionResponse.Failure(StatusCodes.Status400BadRequest, "No KindlingUI component on this page handled the action.");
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
/// Marks the one region of server-rendered HTML an action response may carry. The markers are constant
/// comments, so nothing a consumer supplies is ever written outside Razor's encoding.
/// </summary>
internal static class RegionMarkers
{
    public const string Start = "<!--k-region-->";
    public const string End = "<!--/k-region-->";

    public static string? Extract(MemoryStream page)
    {
        var html = Encoding.UTF8.GetString(page.GetBuffer(), 0, (int)page.Length);

        // With streaming rendering the latest render of a region is appended last, so take the last one.
        var start = html.LastIndexOf(Start, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += Start.Length;
        var end = html.IndexOf(End, start, StringComparison.Ordinal);
        return end < 0 ? null : html[start..end].Trim();
    }
}
