using KindlingUI;
using KindlingUI.Sample.Shadcn.Components;
using KindlingUI.Sample.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddKindlingUI(options => options.Theme = KindlingThemes.Shadcn);
builder.Services.AddSingleton<PeopleStore>();

var app = builder.Build();

app.UseRequestLocalization("en-US");
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();

app.Run();
