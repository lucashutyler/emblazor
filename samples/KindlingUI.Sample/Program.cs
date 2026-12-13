using KindlingUI.Sample.Components;
using KindlingUI.Sample.Data;
using KindlingUI.Sample.Gallery;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddKindlingUI();
builder.Services.AddSingleton<PeopleStore>();
builder.Services.AddSingleton<EnumerationProbe>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<GalleryPreferences>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseAntiforgery();

app.MapStaticAssets();
GalleryPreferences.MapEndpoints(app);
app.MapRazorComponents<App>();

app.Run();

public partial class Program;
