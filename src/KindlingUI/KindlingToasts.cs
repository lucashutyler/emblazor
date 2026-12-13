using System.Text.Json;
using KindlingUI.Actions;

namespace KindlingUI;

public enum ToastLevel
{
    Info,
    Success,
    Warning,
    Error,
}

public sealed record KindlingToast(string Message, ToastLevel Level = ToastLevel.Info, string? Title = null);

/// <summary>
/// Shows toast notifications from any server handler. Inject it and call <see cref="Show"/>: after an
/// action the toasts ride along in the JSON result; after a plain request they render with the page; and
/// across a redirect, from either, they travel in a short-lived cookie, so no state is kept on the server.
/// </summary>
public sealed class KindlingToasts
{
    internal const string CookieName = "kindling-toasts";
    private const int MaxCarried = 5;

    private readonly List<KindlingToast> _pending = [];
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly KindlingRequest _request;
    private bool _redirectHooked;

    internal KindlingToasts(IHttpContextAccessor httpContextAccessor, KindlingRequest request)
    {
        _httpContextAccessor = httpContextAccessor;
        _request = request;
    }

    internal event Action? Changed;

    internal IReadOnlyList<KindlingToast> Pending => _pending;

    public void Show(string message, ToastLevel level = ToastLevel.Info, string? title = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        _pending.Add(new KindlingToast(message, level, title));
        CarryAcrossRedirect();
        Changed?.Invoke();
    }

    public void Info(string message, string? title = null) => Show(message, ToastLevel.Info, title);

    public void Success(string message, string? title = null) => Show(message, ToastLevel.Success, title);

    public void Warning(string message, string? title = null) => Show(message, ToastLevel.Warning, title);

    public void Error(string message, string? title = null) => Show(message, ToastLevel.Error, title);

    internal static IReadOnlyList<KindlingToast> ReadCookie(HttpContext context)
    {
        if (!context.Request.Cookies.TryGetValue(CookieName, out var value) || string.IsNullOrEmpty(value))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<KindlingToast[]>(value, KindlingActionMiddleware.JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    internal static void DeleteCookie(HttpContext context)
    {
        if (!context.Response.HasStarted)
        {
            context.Response.Cookies.Delete(CookieName, new CookieOptions { Path = CookiePath(context) });
        }
    }

    private void CarryAcrossRedirect()
    {
        if (_redirectHooked || _request.IsAction || _httpContextAccessor.HttpContext is not { } context || context.Response.HasStarted)
        {
            return;
        }

        _redirectHooked = true;
        context.Response.OnStarting(() =>
        {
            if (context.Response.StatusCode is >= 300 and < 400)
            {
                CarryInCookie(context);
            }

            return Task.CompletedTask;
        });
    }

    /// <summary>Hands the pending toasts to the next page render, which shows them and deletes the cookie.</summary>
    internal void CarryInCookie(HttpContext context)
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var carried = JsonSerializer.Serialize(_pending.TakeLast(MaxCarried), KindlingActionMiddleware.JsonOptions);
        context.Response.Cookies.Append(CookieName, carried, new CookieOptions
        {
            Path = CookiePath(context),
            HttpOnly = false,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(1),
        });
    }

    private static string CookiePath(HttpContext context) =>
        context.Request.PathBase.HasValue ? context.Request.PathBase.Value! : "/";
}
