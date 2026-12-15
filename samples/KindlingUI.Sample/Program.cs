using KindlingUI.Sample.Components;
using KindlingUI.Sample.Data;
using KindlingUI.Sample.Gallery;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddKindlingUI(options => options.StaticPreview = builder.Configuration.GetValue<bool>("Gallery:StaticPreview"));
builder.Services.AddSingleton<PeopleStore>();
builder.Services.AddSingleton<EnumerationProbe>();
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

app.UseStatusCodePagesWithReExecute("/not-found");
// The demos show dollars and US dates wherever the gallery runs, whatever the server's own culture.
app.UseRequestLocalization("en-US");
app.UseAntiforgery();

app.MapStaticAssets();
GalleryPreferences.MapEndpoints(app);
ImageStore.MapEndpoint(app);
app.MapRazorComponents<App>();

app.Run();

public partial class Program;
