using Emblazor;
using Emblazor.Actions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class EmblazorServiceCollectionExtensions
{
    /// <summary>
    /// Registers Emblazor. This is the only setup a consumer needs: the action middleware is added to the
    /// pipeline automatically and scripts and styles load the first time a component renders.
    /// </summary>
    public static IServiceCollection AddEmblazor(this IServiceCollection services, Action<EmblazorOptions>? configure = null)
    {
        services.AddOptions<EmblazorOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<EmblazorRequest>();
        services.TryAddScoped(sp => new EmblazorPageRequest(sp.GetRequiredService<EmblazorRequest>()));
        services.TryAddScoped(sp => new EmblazorToasts(sp.GetRequiredService<IHttpContextAccessor>(), sp.GetRequiredService<EmblazorRequest>()));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IStartupFilter, EmblazorStartupFilter>());
        return services;
    }
}
