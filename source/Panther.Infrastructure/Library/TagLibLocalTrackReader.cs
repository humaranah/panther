using Panther.Core.Library;
using Panther.Infrastructure.Metadata;

namespace Panther.Infrastructure.Library;

/// <summary>Reads local audio files for the library using TagLibSharp.</summary>
public sealed class TagLibLocalTrackReader : ILocalTrackReader
{
    public ScannedTrack? Read(string filePath)
    {
        try
        {
            // Taken before reading the tags: a change made meanwhile is then detected by the next scan.
            var info = new FileInfo(filePath);
            var stamp = new FileStamp(info.Length, info.LastWriteTimeUtc);

            using var file = TagLib.File.Create(filePath);

            return new ScannedTrack(
                TrackLocation.LocalFile(filePath),
                ReadTags(file, Path.GetFileNameWithoutExtension(filePath)),
                ReadAudioProperties(file),
                stamp,
                file.Tag.GetCoverArt());
        }
        catch (Exception ex) when (ex.IsExpectedReadFailure())
        {
            return null;
        }
    }

    private static TrackTags ReadTags(TagLib.File file, string fileName)
    {
        var tag = file.Tag;

        return new TrackTags(Text(tag.Title) ?? fileName)
        {
            TitleSort = Text(tag.TitleSort),
            Subtitle = Text(tag.Subtitle),
            Album = Text(tag.Album),
            AlbumSort = Text(tag.AlbumSort),
            Artists = Artists(tag.Performers, tag.PerformersSort),
            AlbumArtists = Artists(tag.AlbumArtists, tag.AlbumArtistsSort),
            Composers = Artists(tag.Composers, tag.ComposersSort),
            Genres = [.. tag.Genres.Select(Text).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)],
            Conductor = Text(tag.Conductor),
            RemixedBy = Text(tag.RemixedBy),
            Year = Number(tag.Year),
            TrackNumber = Number(tag.Track),
            TrackCount = Number(tag.TrackCount),
            DiscNumber = Number(tag.Disc),
            DiscCount = Number(tag.DiscCount),
            IsCompilation = IsCompilation(file),
            ReleaseType = Text(tag.MusicBrainzReleaseType),
            Grouping = Text(tag.Grouping),
            Comment = Text(tag.Comment),
            Lyrics = Text(tag.Lyrics),
            Bpm = Number(tag.BeatsPerMinute),
            InitialKey = Text(tag.InitialKey),
            Publisher = Text(tag.Publisher),
            Copyright = Text(tag.Copyright),
            Isrc = Text(tag.ISRC),
            MusicBrainz = new MusicBrainzIds(
                Text(tag.MusicBrainzTrackId),
                Text(tag.MusicBrainzReleaseId),
                Text(tag.MusicBrainzReleaseGroupId),
                Text(tag.MusicBrainzArtistId),
                Text(tag.MusicBrainzReleaseArtistId),
                Text(tag.MusicBrainzDiscId)),
            ReplayGain = ReadReplayGain(tag),
        };
    }

    private static AudioProperties ReadAudioProperties(TagLib.File file)
    {
        var properties = file.Properties;

        return new AudioProperties(
            file.GetCodecName(),
            properties?.Duration ?? TimeSpan.Zero,
            Number(properties?.AudioBitrate ?? 0),
            Number(properties?.AudioSampleRate ?? 0),
            Number(properties?.BitsPerSample ?? 0),
            Number(properties?.AudioChannels ?? 0));
    }

    // The compilation flag is not part of TagLib's common tag, so each tag format is asked.
    private static bool IsCompilation(TagLib.File file) =>
        file.GetTag(TagLib.TagTypes.Id3v2) is TagLib.Id3v2.Tag { IsCompilation: true }
        || file.GetTag(TagLib.TagTypes.Xiph) is TagLib.Ogg.XiphComment { IsCompilation: true };

    private static ReplayGain? ReadReplayGain(TagLib.Tag tag)
    {
        var replayGain = new ReplayGain(
            Finite(tag.ReplayGainTrackGain),
            Finite(tag.ReplayGainTrackPeak),
            Finite(tag.ReplayGainAlbumGain),
            Finite(tag.ReplayGainAlbumPeak));

        return replayGain == new ReplayGain(null, null, null, null) ? null : replayGain;
    }

    // Sort names are matched by position, so they are only usable if there is one per artist.
    private static IReadOnlyList<ArtistName> Artists(string[] names, string[] sortNames) =>
    [
        .. names
            .Select((name, index) => (Name: Text(name), Sort: sortNames.Length == names.Length ? Text(sortNames[index]) : null))
            .Where(artist => artist.Name is not null)
            .Select(artist => new ArtistName(artist.Name!, artist.Sort)),
    ];

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int? Number(long value) => value is > 0 and <= int.MaxValue ? (int)value : null;

    private static double? Finite(double value) => double.IsFinite(value) ? value : null;
}
