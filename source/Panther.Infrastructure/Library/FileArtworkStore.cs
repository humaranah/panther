using System.Security.Cryptography;
using Panther.Core.Library;

namespace Panther.Infrastructure.Library;

/// <summary>Keeps cover images as files named after their content.</summary>
public sealed class FileArtworkStore(string directory) : IArtworkStore
{
    public string Save(byte[] image)
    {
        var path = Path.GetFullPath(Path.Combine(directory, Convert.ToHexStringLower(SHA256.HashData(image)) + Extension(image)));

        if (!File.Exists(path))
        {
            Directory.CreateDirectory(directory);

            // Written aside and moved, so an interrupted write never leaves a truncated image.
            var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
            File.WriteAllBytes(temporary, image);
            File.Move(temporary, path, overwrite: true);
        }

        return path;
    }

    private static string Extension(byte[] image) => image switch
    {
        [0xFF, 0xD8, ..] => ".jpg",
        [0x89, 0x50, 0x4E, 0x47, ..] => ".png",
        _ => ".img",
    };
}
