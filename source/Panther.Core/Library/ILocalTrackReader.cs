namespace Panther.Core.Library;

public interface ILocalTrackReader
{
    /// <summary>
    /// Reads a local audio file for the library. Returns null if the file is missing, cannot be
    /// accessed or is not valid audio, so it is not indexed. Untagged files are valid: their
    /// title is the file name.
    /// </summary>
    ScannedTrack? Read(string filePath);
}
