using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Emblazor.Actions;

internal static class ActionErrors
{
    /// <summary>
    /// Turns an exception from a consumer callback into an action failure: logged with full detail, and
    /// reported to the client so it can restore the previous value and tell the user.
    /// </summary>
    public static ActionResponse FromException(Exception exception, ILogger logger, IHostEnvironment environment, EmblazorStrings strings, string formName)
    {
        logger.LogError(exception, "The Emblazor action handler for form '{FormName}' threw.", formName);
        Trace(exception);
        var message = environment.IsDevelopment()
            ? $"{strings.ServerError} ({exception.GetType().Name}: {exception.Message})"
            : strings.ServerError;
        return ActionResponse.Failure(StatusCodes.Status500InternalServerError, message);
    }

    /// <summary>
    /// An exception answered here never reaches the app's exception handling, so it's put on the request's trace.
    /// </summary>
    public static void Trace(Exception exception)
    {
        Activity.Current?.AddException(exception);
        Activity.Current?.SetStatus(ActivityStatusCode.Error);
    }

    public static bool AntiforgeryPassed(HttpContext context) =>
        context.Features.Get<Microsoft.AspNetCore.Antiforgery.IAntiforgeryValidationFeature>() is { IsValid: true };

    public const string AntiforgeryMissing = "Emblazor actions require antiforgery validation. Call app.UseAntiforgery() after app.UseRouting().";

    public const string UnreadableRequest = "The request was too large for the server, or couldn't be read, so nothing was saved.";

    public const string UnknownForm = "No form named '{0}' is on this page, so nothing handled the action. Reload the page and try again.";

    public const string AntiforgeryFailed = "The request failed antiforgery validation. Reload the page and try again.";
}
