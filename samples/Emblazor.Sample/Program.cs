using Emblazor.Sample.Components;
using Emblazor.Sample.Data;
using Emblazor.Sample.Gallery;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddEmblazor(options => options.StaticPreview = builder.Configuration.GetValue<bool>("Gallery:StaticPreview"));
builder.Services.AddSingleton<PeopleStore>();
builder.Services.AddSingleton<DocumentStore>();
builder.Services.AddSingleton<LedgerStore>();
builder.Services.AddSingleton<ImageStore>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<GalleryPreferences>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

// A Codespace's port forwarder calls the app at localhost and says which address the visitor used in headers.
// Components build links from the current address, so they need that one. The proxy is on loopback, which is trusted.
if (builder.Configuration.GetValue<bool>("CODESPACES"))
{
    app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto });
}

app.UseStatusCodePagesWithReExecute("/not-found");
// The demos show dollars and US dates wherever the gallery runs, whatever the server's own culture. The tests
// set Culture to run the pages under another one.
app.UseRequestLocalization(builder.Configuration["Culture"] ?? "en-US");
app.UseAntiforgery();

app.MapStaticAssets();
GalleryPreferences.MapEndpoints(app);
ImageStore.MapEndpoint(app);
app.MapRazorComponents<App>()
    .AddAdditionalAssemblies([.. app.Services.GetServices<ExtraPages>().Select(pages => pages.Assembly)]);

app.Run();

public partial class Program;
