using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Emblazor.Actions;

/// <summary>Puts the action middleware at the start of the pipeline so consumers never register it.</summary>
internal sealed class EmblazorStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.UseMiddleware<EmblazorActionMiddleware>();
        next(app);
    };
}
