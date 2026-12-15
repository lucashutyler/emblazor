using KindlingUI;
using KindlingUI.Actions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class KindlingServiceCollectionExtensions
{
    /// <summary>
    /// Registers KindlingUI. This is the only setup a consumer needs: the action middleware is added to the
    /// pipeline automatically and scripts and styles load the first time a component renders.
    /// </summary>
    public static IServiceCollection AddKindlingUI(this IServiceCollection services, Action<KindlingOptions>? configure = null)
    {
        services.AddOptions<KindlingOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<KindlingRequest>();
        services.TryAddScoped(sp => new KindlingToasts(sp.GetRequiredService<IHttpContextAccessor>(), sp.GetRequiredService<KindlingRequest>()));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IStartupFilter, KindlingStartupFilter>());
        return services;
    }
}
