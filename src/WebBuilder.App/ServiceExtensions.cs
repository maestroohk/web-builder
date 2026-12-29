using WebBuilder.Core.Workspaces;

namespace WebBuilder.App;

public static class ServiceExtensions
{
    /// <summary>Registers a document type stored under App_Data (or the folder set in <c>DataFolder</c>).</summary>
    public static IServiceCollection AddWorkspace<T>(this IServiceCollection services, string folder)
        where T : class, IWorkspaceDocument =>
        services.AddSingleton(provider =>
        {
            var root = provider.GetRequiredService<IConfiguration>()["DataFolder"]
                ?? Path.Combine(provider.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "App_Data");
            return new Workspace<T>(new JsonDocumentStore<T>(Path.Combine(root, folder)));
        });
}
