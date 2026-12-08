namespace Panther.Core.Services;

public interface ITrackMetadataReader
{
    /// <summary>
    /// Reads the metadata of an audio file. Never fails for readable-but-untagged or unreadable
    /// tag data: the title falls back to the file name and the other fields to empty strings.
    /// </summary>
    TrackMetadata Read(string filePath);
}
