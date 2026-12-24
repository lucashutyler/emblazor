using Emblazor.Sample.Components;
using Emblazor.Sample.Data;
using Emblazor.Sample.Gallery;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddEmblazor(options => options.StaticPreview = builder.Configuration.GetValue<bool>("Gallery:StaticPreview"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(new VisitorLimits());
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<VisitorDataSets>();
builder.Services.AddScoped(services => services.GetRequiredService<VisitorDataSets>().For(services.GetRequiredService<IHttpContextAccessor>().HttpContext!));
builder.Services.AddScoped(services => services.GetRequiredService<VisitorData>().People);
builder.Services.AddScoped(services => services.GetRequiredService<VisitorData>().Documents);
builder.Services.AddScoped(services => services.GetRequiredService<VisitorData>().Ledger);
builder.Services.AddScoped(services => services.GetRequiredService<VisitorData>().Images);
builder.Services.AddScoped<GalleryPreferences>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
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
