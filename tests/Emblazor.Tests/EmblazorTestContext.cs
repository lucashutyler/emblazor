using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Emblazor.Tests;

/// <summary>A bUnit context with Emblazor registered, rendering as static SSR would (no action request).</summary>
public class EmblazorTestContext : BunitContext
{
    public EmblazorTestContext(EmblazorTheme? theme = null)
    {
        Services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        Services.AddEmblazor(options =>
        {
            if (theme is not null)
            {
                options.Theme = theme;
            }
        });
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;

        public string ApplicationName { get; set; } = "Emblazor.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
