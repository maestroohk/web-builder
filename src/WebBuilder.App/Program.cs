using WebBuilder.App;
using WebBuilder.App.Components;
using WebBuilder.Core.Sites;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddWorkspace<Site>("sites");

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error", createScopeForErrors: true);

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapSiteEndpoints();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
