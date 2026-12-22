using Emblazor.Sample.Data;
using Emblazor.Sample.Gallery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.TestHost;

public static class TestHostExtensions
{
    /// <summary>Turns the gallery into the tests' app: adds the probe pages, and gives each test its own data.</summary>
    public static IWebHostBuilder AddTestHost(this IWebHostBuilder builder) => builder.ConfigureServices(services =>
    {
        services.AddSingleton(new ExtraPages(typeof(TestHostExtensions).Assembly));
        services.AddSingleton<TestDataSets>();
        services.AddSingleton<IStartupFilter, PathBaseFilter>();
        services.AddScoped(provider => Current(provider).People);
        services.AddScoped(provider => Current(provider).Documents);
        services.AddScoped(provider => Current(provider).Images);
        services.AddScoped(provider => Current(provider).Ledger);
        services.AddScoped(provider => Current(provider).Enumeration);
    });

    /// <summary>Also serves the app under <c>/base</c>, as an app's own <c>UsePathBase</c> would.</summary>
    private sealed class PathBaseFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UsePathBase("/base");
            next(app);
        };
    }

    private static TestData Current(IServiceProvider provider)
    {
        var id = provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request.Headers[TestDataSets.Header].ToString();
        return string.IsNullOrEmpty(id)
            ? throw new InvalidOperationException($"Data was asked for without a {TestDataSets.Header} header, so there's no telling which test's it is.")
            : provider.GetRequiredService<TestDataSets>().For(id);
    }
}
