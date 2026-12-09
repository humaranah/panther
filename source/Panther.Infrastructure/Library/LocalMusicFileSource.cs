using System.IO.Enumeration;
using Panther.Core.Library;

namespace Panther.Infrastructure.Library;

/// <summary>
/// Walks a folder tree getting the name, size and date of each file in a single pass. Hidden and
/// system entries are skipped, and so are links to folders, which could form cycles.
/// </summary>
public sealed class LocalMusicFileSource : IMusicFileSource
{
    // Only formats with a working decoder: add the others as their decoders are implemented.
    private static readonly string[] Extensions = [".wav", ".flac", ".mp3"];

    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
    };

    public IEnumerable<LocalAudioFile> Enumerate(string folderPath) =>
        new FileSystemEnumerable<LocalAudioFile>(folderPath, ToAudioFile, Options)
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory && IsSupported(entry.FileName),
            // Cloud folders such as OneDrive's are reparse points too, but not links.
            ShouldRecursePredicate = (ref FileSystemEntry entry) =>
                !entry.Attributes.HasFlag(FileAttributes.ReparsePoint)
                || new DirectoryInfo(entry.ToFullPath()).LinkTarget is null,
        };

    private static LocalAudioFile ToAudioFile(ref FileSystemEntry entry) =>
        new(entry.ToFullPath(), new FileStamp(entry.Length, entry.LastWriteTimeUtc.UtcDateTime));

    private static bool IsSupported(ReadOnlySpan<char> fileName)
    {
        var extension = Path.GetExtension(fileName);

        foreach (var supported in Extensions)
        {
            if (extension.Equals(supported, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
