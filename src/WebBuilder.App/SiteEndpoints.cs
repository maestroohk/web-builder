using WebBuilder.Core.Common;
using WebBuilder.Core.Sites;
using WebBuilder.Core.Sites.Export;
using WebBuilder.Core.Workspaces;

namespace WebBuilder.App;

public static class SiteEndpoints
{
    public static string DownloadUrl(Guid id, ExportTarget target, bool fullProject) =>
        $"/download/site/{id}?target={target}&fullProject={fullProject}";

    public static void MapSiteEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/site.css", () => Results.Text(SiteAssets.CompiledCss, "text/css"));

        app.MapGet("/download/site/{id:guid}", (Guid id, ExportTarget target, bool fullProject, Workspace<Site> sites) =>
            sites.Find(id)?.Document is { } site
                ? Results.File(
                    ZipArchiver.Create(SiteExporter.Export(site, target, fullProject)),
                    "application/zip",
                    $"{Naming.Slug(site.Name)}-{target.ToString().ToLowerInvariant()}.zip")
                : Results.NotFound());
    }
}
