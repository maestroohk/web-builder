using System.IO.Compression;
using System.Text;

namespace WebBuilder.Core.Common;

public static class ZipArchiver
{
    public static byte[] Create(IEnumerable<CodeFile> files)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                using var stream = archive.CreateEntry(file.Path, CompressionLevel.Fastest).Open();
                stream.Write(Encoding.UTF8.GetBytes(file.Content));
            }
        }

        return buffer.ToArray();
    }
}
