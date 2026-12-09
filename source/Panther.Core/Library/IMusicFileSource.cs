namespace Panther.Core.Library;

/// <summary>An audio file found on disk.</summary>
public sealed record LocalAudioFile(string Path, FileStamp Stamp);

public interface IMusicFileSource
{
    /// <summary>
    /// The audio files the player supports in a folder and its subfolders. Enumeration is lazy.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The folder is not available.</exception>
    IEnumerable<LocalAudioFile> Enumerate(string folderPath);
}
