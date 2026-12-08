using Panther.Core.Services;
using TagLib;

namespace Panther.Infrastructure.Metadata;

/// <summary>Reads track metadata from audio file tags using TagLibSharp.</summary>
public sealed class TagLibTrackMetadataReader : ITrackMetadataReader
{
    public TrackMetadata Read(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);

        try
        {
            using var file = TagLib.File.Create(filePath);
            var tag = file.Tag;

            return new TrackMetadata(
                string.IsNullOrWhiteSpace(tag.Title) ? fileName : tag.Title,
                tag.FirstPerformer ?? string.Empty,
                tag.Album ?? string.Empty,
                GetCoverArt(tag),
                GetCodecName(file),
                file.Properties?.AudioBitrate ?? 0,
                file.Properties?.AudioSampleRate ?? 0);
        }
        catch (Exception ex) when (ex is CorruptFileException or UnsupportedFormatException or IOException or UnauthorizedAccessException)
        {
            return new TrackMetadata(fileName, string.Empty, string.Empty);
        }
    }

    private static string GetCodecName(TagLib.File file) => file switch
    {
        TagLib.Flac.File => "FLAC",
        TagLib.Mpeg.AudioFile => "MP3",
        TagLib.Riff.File => "WAV",
        TagLib.Ogg.File => "Ogg Vorbis",
        _ => Path.GetExtension(file.Name).TrimStart('.').ToUpperInvariant(),
    };

    private static byte[]? GetCoverArt(Tag tag)
    {
        var pictures = tag.Pictures;
        var cover = pictures.FirstOrDefault(p => p.Type == PictureType.FrontCover)
            ?? pictures.FirstOrDefault(p => p.Data.Count > 0);

        return cover is { Data.Count: > 0 } ? cover.Data.Data : null;
    }
}
