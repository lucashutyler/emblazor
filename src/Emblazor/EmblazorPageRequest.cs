using Emblazor.Actions;

namespace Emblazor;

/// <summary>
/// What kind of request the page is serving. Inject it to skip work whose only use is in the page's HTML, which an
/// action request throws away.
/// </summary>
public sealed class EmblazorPageRequest
{
    private readonly EmblazorRequest _request;

    internal EmblazorPageRequest(EmblazorRequest request) => _request = request;

    /// <summary>True when the client runtime posted an action and only its result is returned.</summary>
    public bool IsAction => _request.IsAction;
}
