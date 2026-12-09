using Panther.Core.Services;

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
                tag.GetCoverArt(),
                file.GetCodecName(),
                file.Properties?.AudioBitrate ?? 0,
                file.Properties?.AudioSampleRate ?? 0);
        }
        catch (Exception ex) when (ex.IsExpectedReadFailure())
        {
            return new TrackMetadata(fileName, string.Empty, string.Empty);
        }
    }
}
