using System.Text.Json;
using Emblazor.Actions;

namespace Emblazor;

public enum ToastLevel
{
    Info,
    Success,
    Warning,
    Error,
}

public sealed record EmblazorToast(string Message, ToastLevel Level = ToastLevel.Info, string? Title = null);

/// <summary>
/// Shows toast notifications from any server handler. Inject it and call <see cref="Show"/>: after an
/// action the toasts ride along in the JSON result; after a plain request they render with the page; and
/// across a redirect, from either, they travel in a short-lived cookie, so no state is kept on the server.
/// </summary>
public sealed class EmblazorToasts
{
    internal const string CookieName = "emblazor-toasts";
    private const int MaxCarried = 5;

    // Browsers silently drop a cookie over 4096 bytes, name and attributes included.
    private const int MaxCookieValueLength = 3800;

    private readonly List<EmblazorToast> _pending = [];
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly EmblazorRequest _request;
    private bool _redirectHooked;
    private string? _cookiePath;

    internal EmblazorToasts(IHttpContextAccessor httpContextAccessor, EmblazorRequest request)
    {
        _httpContextAccessor = httpContextAccessor;
        _request = request;
    }

    internal event Action? Changed;

    internal IReadOnlyList<EmblazorToast> Pending => _pending;

    public void Show(string message, ToastLevel level = ToastLevel.Info, string? title = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        _pending.Add(new EmblazorToast(message, level, title));
        // Taken now: an app's UsePathBase has put it back by the time the action middleware writes the cookie.
        if (_httpContextAccessor.HttpContext is { } context)
        {
            _cookiePath = CookiePath(context);
        }

        CarryAcrossRedirect();
        Changed?.Invoke();
    }

    public void Info(string message, string? title = null) => Show(message, ToastLevel.Info, title);

    public void Success(string message, string? title = null) => Show(message, ToastLevel.Success, title);

    public void Warning(string message, string? title = null) => Show(message, ToastLevel.Warning, title);

    public void Error(string message, string? title = null) => Show(message, ToastLevel.Error, title);

    internal static IReadOnlyList<EmblazorToast> ReadCookie(HttpContext context)
    {
        if (!context.Request.Cookies.TryGetValue(CookieName, out var value) || string.IsNullOrEmpty(value))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<EmblazorToast[]>(value, EmblazorActionMiddleware.JsonOptions) ?? [];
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

        context.Response.Cookies.Append(CookieName, CookieValue(_pending.TakeLast(MaxCarried).ToArray()), new CookieOptions
        {
            Path = _cookiePath ?? CookiePath(context),
            HttpOnly = false,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(1),
        });
    }

    /// <summary>The toasts as JSON, with the longest texts cut short until the cookie is small enough to keep.</summary>
    private static string CookieValue(EmblazorToast[] toasts)
    {
        while (true)
        {
            var json = JsonSerializer.Serialize(toasts, EmblazorActionMiddleware.JsonOptions);
            if (Uri.EscapeDataString(json).Length <= MaxCookieValueLength)
            {
                return json;
            }

            var longest = 0;
            for (var i = 1; i < toasts.Length; i++)
            {
                if (TextLength(toasts[i]) > TextLength(toasts[longest]))
                {
                    longest = i;
                }
            }

            var toast = toasts[longest];
            toasts[longest] = toast.Message.Length >= (toast.Title?.Length ?? 0)
                ? toast with { Message = Shorten(toast.Message) }
                : toast with { Title = Shorten(toast.Title!) };
        }

        static int TextLength(EmblazorToast toast) => toast.Message.Length + (toast.Title?.Length ?? 0);
    }

    private static string Shorten(string text)
    {
        var length = text.Length * 3 / 4;
        if (length > 0 && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length] + "…";
    }

    internal static string CookiePath(HttpContext context) =>
        context.Request.PathBase.HasValue ? context.Request.PathBase.Value! : "/";
}
