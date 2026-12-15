using System.Text.Json.Serialization;

namespace KindlingUI.Actions;

/// <summary>The compact JSON body returned for an action request.</summary>
internal sealed record ActionResponse
{
    [JsonIgnore]
    public int StatusCode { get; init; } = StatusCodes.Status200OK;

    /// <summary>When true, the middleware fills <see cref="Region"/> from the page's single region marker.</summary>
    [JsonIgnore]
    public bool WantsRegion { get; init; }

    public bool Ok { get; init; } = true;

    public string? Error { get; init; }

    /// <summary>What kind of failure this is, one of <see cref="ActionCodes"/>, when the client has to tell it apart.</summary>
    public string? Code { get; init; }

    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }

    public object? Data { get; init; }

    public string? Region { get; init; }

    /// <summary>For a region query: each requested component's HTML, by its <c>data-k-id</c>.</summary>
    public IReadOnlyDictionary<string, string>? Regions { get; init; }

    public string? Redirect { get; init; }

    public IReadOnlyList<KindlingToast>? Toasts { get; init; }

    public static ActionResponse Success(object? data = null) => new() { Data = data };

    public static ActionResponse Invalid(IReadOnlyDictionary<string, string[]> errors, object? data = null) =>
        new() { Ok = false, Errors = errors, Data = data, StatusCode = StatusCodes.Status422UnprocessableEntity };

    public static ActionResponse Failure(int statusCode, string error, string? code = null) =>
        new() { Ok = false, Error = error, Code = code, StatusCode = statusCode };
}

internal static class ActionCodes
{
    /// <summary>The antiforgery token is missing, expired or belongs to another sign-in.</summary>
    public const string Antiforgery = "antiforgery";

    /// <summary>The page redirected, e.g. to a sign-in page, before any component handled the action.</summary>
    public const string Redirected = "redirected";
}
