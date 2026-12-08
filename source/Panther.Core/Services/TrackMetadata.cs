namespace Panther.Core.Services;

/// <summary>Descriptive information about a track, as shown in the player.</summary>
/// <param name="CoverArt">The encoded image (JPEG, PNG...) embedded in the file, or null if it has none.</param>
/// <param name="Codec">Short name of the audio format (FLAC, MP3...), or empty if unknown.</param>
/// <param name="BitrateKbps">Audio bitrate in kbit/s, or 0 if unknown.</param>
/// <param name="SampleRateHz">Sample rate in Hz, or 0 if unknown.</param>
public record TrackMetadata(
    string Title,
    string Artist,
    string Album,
    byte[]? CoverArt = null,
    string Codec = "",
    int BitrateKbps = 0,
    int SampleRateHz = 0);
