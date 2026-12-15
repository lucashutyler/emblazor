using Emblazor;
using Emblazor.Sample.Tailwind.Components;
using Emblazor.Sample.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddEmblazor(options => options.Theme = EmblazorThemes.Tailwind);
builder.Services.AddSingleton<PeopleStore>();
builder.Services.AddSingleton<DocumentStore>();
builder.Services.AddSingleton<ImageStore>();

var app = builder.Build();

app.UseRequestLocalization("en-US");
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();
ImageStore.MapEndpoint(app);

app.Run();
