using Panther.Infrastructure.Metadata;

namespace Panther.Infrastructure.Tests.Metadata;

public sealed class TagLibTrackMetadataReaderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("panther-metadata-").FullName;
    private readonly TagLibTrackMetadataReader _sut = new();

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Read_TaggedFile_ReturnsItsTags()
    {
        var path = CreateWav("tagged.wav");
        using (var file = TagLib.File.Create(path))
        {
            file.Tag.Title = "Midnight Prowl";
            file.Tag.Performers = ["The Night Cats"];
            file.Tag.Album = "Nine Lives";
            file.Save();
        }

        var metadata = _sut.Read(path);

        Assert.Equal("Midnight Prowl", metadata.Title);
        Assert.Equal("The Night Cats", metadata.Artist);
        Assert.Equal("Nine Lives", metadata.Album);
    }

    [Fact]
    public void Read_FileWithPictures_PrefersTheFrontCover()
    {
        byte[] front = [10, 20, 30, 40];
        byte[] back = [1, 2, 3];
        var path = CreateWav("covers.wav");
        using (var file = TagLib.File.Create(path))
        {
            file.Tag.Pictures =
            [
                new TagLib.Picture(new TagLib.ByteVector(back)) { Type = TagLib.PictureType.BackCover, MimeType = "image/png" },
                new TagLib.Picture(new TagLib.ByteVector(front)) { Type = TagLib.PictureType.FrontCover, MimeType = "image/png" },
            ];
            file.Save();
        }

        var metadata = _sut.Read(path);

        Assert.Equal(front, metadata.CoverArt);
    }

    [Fact]
    public void Read_FileWithoutPictures_HasNoCoverArt()
    {
        var path = CreateWav("plain.wav");

        Assert.Null(_sut.Read(path).CoverArt);
    }

    [Fact]
    public void Read_WavFile_ReturnsItsAudioProperties()
    {
        var path = CreateWav("properties.wav"); // 8 kHz, 16-bit mono

        var metadata = _sut.Read(path);

        Assert.Equal("WAV", metadata.Codec);
        Assert.Equal(8000, metadata.SampleRateHz);
        Assert.Equal(128, metadata.BitrateKbps);
    }

    [Fact]
    public void Read_UntaggedFile_FallsBackToFileName()
    {
        var path = CreateWav("Untitled Song.wav");

        var metadata = _sut.Read(path);

        Assert.Equal("Untitled Song", metadata.Title);
        Assert.Equal(string.Empty, metadata.Artist);
        Assert.Equal(string.Empty, metadata.Album);
    }

    [Fact]
    public void Read_UnreadableFile_FallsBackToFileName()
    {
        var path = Path.Combine(_directory, "broken.mp3");
        File.WriteAllText(path, "this is not audio");

        var metadata = _sut.Read(path);

        Assert.Equal("broken", metadata.Title);
    }

    [Fact]
    public void Read_MissingFile_FallsBackToFileName()
    {
        var metadata = _sut.Read(Path.Combine(_directory, "missing.flac"));

        Assert.Equal("missing", metadata.Title);
    }

    private string CreateWav(string name)
    {
        const int sampleRate = 8000, dataSize = 800;
        var path = Path.Combine(_directory, name);
        using var stream = File.Create(path);
        using var w = new BinaryWriter(stream);
        w.Write("RIFF"u8.ToArray());
        w.Write(36 + dataSize);
        w.Write("WAVEfmt "u8.ToArray());
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(sampleRate);
        w.Write(sampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8.ToArray());
        w.Write(dataSize);
        w.Write(new byte[dataSize]);
        return path;
    }
}
