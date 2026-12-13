using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace KindlingUI.Tests;

/// <summary>A bUnit context with KindlingUI registered, rendering as static SSR would (no action request).</summary>
public class KindlingTestContext : BunitContext
{
    public KindlingTestContext(KindlingTheme? theme = null)
    {
        Services.AddSingleton<IHostEnvironment>(new TestHostEnvironment());
        Services.AddKindlingUI(options =>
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

        public string ApplicationName { get; set; } = "KindlingUI.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
