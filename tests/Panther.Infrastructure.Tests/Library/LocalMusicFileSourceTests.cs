using Microsoft.Data.Sqlite;
using Panther.Core.Library;
using Panther.Infrastructure.Library;

namespace Panther.Infrastructure.Tests.Library;

public sealed class LocalMusicFileSourceTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("panther-files-").FullName;
    private readonly LocalMusicFileSource _sut = new();

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Enumerate_ReturnsSupportedFilesFromAllSubfolders()
    {
        string[] expected = [Create("a.wav"), Create("b.FLAC"), Create("sub", "deeper", "c.Mp3")];
        Create("cover.jpg");
        Create("d.ogg");
        Create("e.m4a");

        var paths = _sut.Enumerate(_directory).Select(file => file.Path);

        Assert.Equal(expected.Order(), paths.Order());
    }

    [Fact]
    public void Enumerate_ReturnsTheStampOfEachFile()
    {
        var info = new FileInfo(Create("a.wav"));

        var file = Assert.Single(_sut.Enumerate(_directory));

        Assert.Equal(new FileStamp(info.Length, info.LastWriteTimeUtc), file.Stamp);
    }

    [Fact]
    public void Enumerate_MissingFolder_Throws() => Assert.Throws<DirectoryNotFoundException>(
        () => _sut.Enumerate(Path.Combine(_directory, "nope")).ToList());

    [Fact]
    public async Task ScanningTwice_WithRealComponents_ReadsEachFileOnlyOnce()
    {
        var music = Path.Combine(_directory, "music");
        Directory.CreateDirectory(music);
        TestAudioFiles.WriteWav(Path.Combine(music, "a.wav"));
        TestAudioFiles.WriteFlac(Path.Combine(music, "b.flac"));
        TestAudioFiles.WriteMp3(Path.Combine(music, "c.mp3"));
        var database = new LibraryDatabase(Path.Combine(_directory, "library.db"));
        var folders = new SqliteMusicFolderStore(database);
        await folders.AddFolderAsync(music);
        var scanner = new LibraryScanner(
            folders,
            _sut,
            new TagLibLocalTrackReader(),
            new SqliteLibraryIndex(database, new FileArtworkStore(Path.Combine(_directory, "artwork"))));

        var first = await scanner.ScanAsync();
        var second = await scanner.ScanAsync();
        File.Delete(Path.Combine(music, "a.wav"));
        var third = await scanner.ScanAsync();

        Assert.Equal((3, 0, 0), (first.Added, first.Updated, first.Missing));
        Assert.Equal((0, 0, 0), (second.Added, second.Updated, second.Missing));
        Assert.Equal((0, 0, 1), (third.Added, third.Updated, third.Missing));
        Assert.Equal(2, (await new SqliteLibraryCatalog(database).GetSongsAsync()).Count);
    }

    private string Create(params string[] parts)
    {
        var path = Path.Combine([_directory, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }
}
