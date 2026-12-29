using System.Diagnostics;
using System.Runtime.CompilerServices;
using WebBuilder.Core.Common;

namespace WebBuilder.Tests;

/// <summary>Writes generated files under artifacts/exports so they can be built and inspected.</summary>
internal static class TestFiles
{
    public static string Write(string name, IEnumerable<CodeFile> files, [CallerFilePath] string caller = "")
    {
        var root = Path.GetFullPath(Path.Combine(RepositoryRoot(caller), "artifacts", "exports", name));
        DeleteOldSources(root);
        foreach (var file in files)
        {
            var path = Path.Combine(root, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, file.Content);
        }

        return root;
    }

    /// <summary>Clears files from the last run, but keeps installed packages and build caches.</summary>
    private static void DeleteOldSources(string root)
    {
        if (!Directory.Exists(root)) return;
        string[] keep = ["bin", "obj", "node_modules", ".next", "package-lock.json"];
        foreach (var entry in new DirectoryInfo(root).EnumerateFileSystemInfos().Where(entry => !keep.Contains(entry.Name)))
        {
            if (entry is DirectoryInfo folder) folder.Delete(recursive: true);
            else entry.Delete();
        }
    }

    public static async Task DotnetBuild(string folder)
    {
        // An empty props file stops the export from inheriting this repository's settings.
        await File.WriteAllTextAsync(Path.Combine(folder, "Directory.Build.props"), "<Project />");
        await Run("dotnet", "build -nologo -v q -warnaserror -nodeReuse:false", folder);
    }

    public static async Task Run(string program, string arguments, string folder)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(start)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0, output);
    }

    private static string RepositoryRoot(string from)
    {
        var folder = Path.GetDirectoryName(from)!;
        while (!File.Exists(Path.Combine(folder, "WebBuilder.slnx"))) folder = Path.GetDirectoryName(folder)!;
        return folder;
    }
}
