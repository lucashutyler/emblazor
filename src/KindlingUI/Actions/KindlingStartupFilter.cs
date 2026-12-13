using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace KindlingUI.Actions;

/// <summary>Puts the action middleware at the start of the pipeline so consumers never register it.</summary>
internal sealed class KindlingStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.UseMiddleware<KindlingActionMiddleware>();
        next(app);
    };
}
