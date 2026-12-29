using WebBuilder.App;
using WebBuilder.App.Components;
using WebBuilder.App.Pdfs;
using WebBuilder.Core.Sites;
using WebBuilder.Pdf.Model;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddWorkspace<Site>("sites");
builder.Services.AddWorkspace<PdfTemplate>("documents");
builder.Services.AddSingleton<PreviewService>();
builder.Services.AddHostedService<PreviewWarmUp>();

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error", createScopeForErrors: true);

// API callers get the plain status and message; people get a page.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    pages => pages.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseAntiforgery();
app.MapStaticAssets();
app.MapSiteEndpoints();
app.MapPdfEndpoints();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
