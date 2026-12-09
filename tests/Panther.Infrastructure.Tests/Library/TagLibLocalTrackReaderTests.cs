using Panther.Core.Library;
using Panther.Infrastructure.Library;

namespace Panther.Infrastructure.Tests.Library;

public sealed class TagLibLocalTrackReaderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("panther-library-").FullName;
    private readonly TagLibLocalTrackReader _sut = new();

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Theory]
    [InlineData("wav")]
    [InlineData("flac")]
    [InlineData("mp3")]
    public void Read_TaggedFile_ReturnsDescriptiveTags(string extension)
    {
        var path = CreateTagged(extension, tag =>
        {
            tag.Title = "Midnight Prowl";
            tag.TitleSort = "Prowl, Midnight";
            tag.Subtitle = "Live";
            tag.Album = "Nine Lives";
            tag.AlbumSort = "Lives, Nine";
            tag.Genres = ["Jazz", "Ambient"];
            tag.Year = 1998;
            tag.Track = 3;
            tag.TrackCount = 12;
            tag.Disc = 1;
            tag.DiscCount = 2;
            tag.Grouping = "Suite";
            tag.Comment = "Remastered";
            tag.Lyrics = "Meow";
            tag.BeatsPerMinute = 92;
            tag.Conductor = "A. Conductor";
            tag.Copyright = "(c) Cats";
        });

        var tags = _sut.Read(path)!.Tags;

        Assert.Equal("Midnight Prowl", tags.Title);
        Assert.Equal("Prowl, Midnight", tags.TitleSort);
        Assert.Equal("Live", tags.Subtitle);
        Assert.Equal("Nine Lives", tags.Album);
        Assert.Equal("Lives, Nine", tags.AlbumSort);
        Assert.Equal(["Jazz", "Ambient"], tags.Genres);
        Assert.Equal(1998, tags.Year);
        Assert.Equal(3, tags.TrackNumber);
        Assert.Equal(12, tags.TrackCount);
        Assert.Equal(1, tags.DiscNumber);
        Assert.Equal(2, tags.DiscCount);
        Assert.Equal("Suite", tags.Grouping);
        Assert.Equal("Remastered", tags.Comment);
        Assert.Equal("Meow", tags.Lyrics);
        Assert.Equal(92, tags.Bpm);
        Assert.Equal("A. Conductor", tags.Conductor);
        Assert.Equal("(c) Cats", tags.Copyright);
    }

    [Theory]
    [InlineData("wav")]
    [InlineData("flac")]
    [InlineData("mp3")]
    public void Read_TaggedFile_ReturnsIdentifiersAndExtendedTags(string extension)
    {
        var path = CreateTagged(extension, tag =>
        {
            tag.ISRC = "USRC17607839";
            tag.Publisher = "Feline Records";
            tag.RemixedBy = "DJ Paws";
            tag.InitialKey = "Am";
            tag.MusicBrainzTrackId = "track-id";
            tag.MusicBrainzReleaseId = "release-id";
            tag.MusicBrainzReleaseGroupId = "group-id";
            tag.MusicBrainzArtistId = "artist-id";
            tag.MusicBrainzReleaseArtistId = "release-artist-id";
            tag.MusicBrainzDiscId = "disc-id";
            tag.MusicBrainzReleaseType = "album";
        });

        var tags = _sut.Read(path)!.Tags;

        Assert.Equal("USRC17607839", tags.Isrc);
        Assert.Equal("Feline Records", tags.Publisher);
        Assert.Equal("DJ Paws", tags.RemixedBy);
        Assert.Equal("Am", tags.InitialKey);
        Assert.Equal("album", tags.ReleaseType);
        Assert.Equal(
            new MusicBrainzIds("track-id", "release-id", "group-id", "artist-id", "release-artist-id", "disc-id"),
            tags.MusicBrainz);
    }

    [Theory]
    [InlineData("wav")]
    [InlineData("flac")]
    [InlineData("mp3")]
    public void Read_FileWithReplayGain_ReturnsIt(string extension)
    {
        var path = CreateTagged(extension, tag =>
        {
            tag.ReplayGainTrackGain = -6.5;
            tag.ReplayGainTrackPeak = 0.98;
            tag.ReplayGainAlbumGain = -7.25;
            tag.ReplayGainAlbumPeak = 0.99;
        });

        var replayGain = _sut.Read(path)!.Tags.ReplayGain!;

        Assert.Equal(-6.5, replayGain.TrackGainDb!.Value, 2);
        Assert.Equal(0.98, replayGain.TrackPeak!.Value, 2);
        Assert.Equal(-7.25, replayGain.AlbumGainDb!.Value, 2);
        Assert.Equal(0.99, replayGain.AlbumPeak!.Value, 2);
    }

    [Theory]
    [InlineData("wav")]
    [InlineData("flac")]
    [InlineData("mp3")]
    public void Read_SeveralArtists_KeepsTheirOrderAndSortNames(string extension)
    {
        var path = CreateTagged(extension, tag =>
        {
            tag.Performers = ["The Night Cats", "Rainforest Unit"];
            tag.PerformersSort = ["Night Cats, The", "Rainforest Unit"];
            tag.AlbumArtists = ["The Night Cats"];
            tag.Composers = ["Felix"];
        });

        var tags = _sut.Read(path)!.Tags;

        Assert.Equal(
            [new ArtistName("The Night Cats", "Night Cats, The"), new ArtistName("Rainforest Unit", "Rainforest Unit")],
            tags.Artists);
        Assert.Equal([new ArtistName("The Night Cats")], tags.AlbumArtists);
        Assert.Equal([new ArtistName("Felix")], tags.Composers);
    }

    [Theory]
    [InlineData("flac", TagLib.TagTypes.Xiph)]
    [InlineData("mp3", TagLib.TagTypes.Id3v2)]
    [InlineData("wav", TagLib.TagTypes.Id3v2)]
    public void Read_CompilationFlag_IsReported(string extension, TagLib.TagTypes tagType)
    {
        var path = Create(extension);
        using (var file = TagLib.File.Create(path))
        {
            switch (file.GetTag(tagType, true))
            {
                case TagLib.Ogg.XiphComment xiph:
                    xiph.IsCompilation = true;
                    break;
                case TagLib.Id3v2.Tag id3:
                    id3.IsCompilation = true;
                    break;
            }

            file.Save();
        }

        Assert.True(_sut.Read(path)!.Tags.IsCompilation);
    }

    [Theory]
    [InlineData("wav")]
    [InlineData("flac")]
    [InlineData("mp3")]
    public void Read_UntaggedFile_UsesFileNameAndLeavesTheRestEmpty(string extension)
    {
        var tags = _sut.Read(Create(extension))!.Tags;

        Assert.Equal("sample", tags.Title);
        Assert.Null(tags.Album);
        Assert.Null(tags.Year);
        Assert.Null(tags.TrackNumber);
        Assert.Null(tags.ReplayGain);
        Assert.False(tags.IsCompilation);
        Assert.Empty(tags.Artists);
        Assert.Empty(tags.Genres);
        Assert.Equal(new MusicBrainzIds(), tags.MusicBrainz);
    }

    [Theory]
    [InlineData("wav", "WAV", 8000, 16, 1)]
    [InlineData("flac", "FLAC", 96000, 24, 2)]
    [InlineData("mp3", "MP3", 44100, null, 2)]
    public void Read_ReturnsAudioProperties(string extension, string codec, int sampleRate, int? bits, int channels)
    {
        var audio = _sut.Read(Create(extension))!.Audio;

        Assert.Equal(codec, audio.Codec);
        Assert.Equal(sampleRate, audio.SampleRateHz);
        Assert.Equal(bits, audio.BitsPerSample);
        Assert.Equal(channels, audio.Channels);
        Assert.True(audio.Duration > TimeSpan.Zero);
    }

    [Fact]
    public void Read_ReturnsLocationAndFileStamp()
    {
        var path = Create("wav");
        var info = new FileInfo(path);

        var track = _sut.Read(path)!;

        Assert.Equal(new TrackLocation(TrackSourceKind.Local, path), track.Location);
        Assert.Equal(new FileStamp(info.Length, info.LastWriteTimeUtc), track.File);
    }

    [Fact]
    public void Read_FileWithCover_ReturnsIt()
    {
        byte[] cover = [10, 20, 30, 40];
        var path = CreateTagged("flac", tag => tag.Pictures =
        [
            new TagLib.Picture(new TagLib.ByteVector(cover)) { Type = TagLib.PictureType.FrontCover, MimeType = "image/png" },
        ]);

        Assert.Equal(cover, _sut.Read(path)!.CoverArt);
    }

    [Fact]
    public void Read_InvalidAudio_ReturnsNull()
    {
        var path = Path.Combine(_directory, "broken.flac");
        File.WriteAllText(path, "this is not audio");

        Assert.Null(_sut.Read(path));
    }

    [Fact]
    public void Read_MissingFile_ReturnsNull() =>
        Assert.Null(_sut.Read(Path.Combine(_directory, "missing.flac")));

    private string Create(string extension)
    {
        var path = Path.Combine(_directory, $"sample.{extension}");
        Action<string> write = extension switch
        {
            "wav" => TestAudioFiles.WriteWav,
            "flac" => TestAudioFiles.WriteFlac,
            _ => TestAudioFiles.WriteMp3,
        };
        write(path);
        return path;
    }

    private string CreateTagged(string extension, Action<TagLib.Tag> apply)
    {
        var path = Create(extension);
        using var file = TagLib.File.Create(path);
        apply(file.Tag);
        file.Save();
        return path;
    }
}
