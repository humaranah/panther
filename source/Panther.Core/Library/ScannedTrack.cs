namespace Panther.Core.Library;

/// <summary>Technical properties of the audio stream. Values the format does not provide are null.</summary>
/// <param name="Codec">Short name of the audio format (FLAC, MP3...).</param>
public sealed record AudioProperties(
    string Codec,
    TimeSpan Duration,
    int? BitrateKbps,
    int? SampleRateHz,
    int? BitsPerSample,
    int? Channels);

/// <summary>Cheap-to-read file attributes, used to detect changes without reading the tags again.</summary>
public sealed record FileStamp(long SizeBytes, DateTime LastWriteTimeUtc);

/// <summary>Everything the library stores about a track, as read from its source.</summary>
/// <param name="CoverArt">The encoded image embedded in the file, or null if it has none.</param>
public sealed record ScannedTrack(
    TrackLocation Location,
    TrackTags Tags,
    AudioProperties Audio,
    FileStamp? File = null,
    byte[]? CoverArt = null);
