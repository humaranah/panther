using Moq;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class AlbumsViewModelTests
{
    private static readonly string FirstPath = Path.GetFullPath("first.flac");
    private static readonly string SecondPath = Path.GetFullPath("second.flac");

    private readonly Mock<ILibraryCatalog> _catalog = new();
    private readonly Mock<ILibraryScanner> _scanner = new();
    private readonly Mock<IAudioPlayer> _audio = new();
    private readonly PlayerViewModel _player;

    public AlbumsViewModelTests()
    {
        _audio.SetupGet(p => p.Volume).Returns(1.0);
        _player = new PlayerViewModel(_audio.Object, Mock.Of<ITrackMetadataReader>(m => m.Read(It.IsAny<string>()) == new TrackMetadata("T", "A", "B")), new ImmediateDispatcher());
        SetAlbums(Album(1, "Black Fur", "The Night Cats", 1999, 2, "black.jpg"), Album(2, "Understory", null, null, 1, null));
        SetSongs(1, Song(10, FirstPath, "Midnight Prowl", track: 1), Song(11, SecondPath, "Black Fur", track: 2));
        SetSongs(2, Song(20, Path.GetFullPath("canopy.flac"), "Canopy", track: 1));
    }

    private AlbumsViewModel CreateSut() => new(_catalog.Object, _scanner.Object, _player, new ImmediateDispatcher());

    private void SetAlbums(params AlbumItem[] albums) =>
        _catalog.Setup(c => c.GetAlbumsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(albums);

    private void SetSongs(long albumId, params SongItem[] songs) =>
        _catalog.Setup(c => c.GetSongsAsync(It.Is<SongFilter?>(f => f != null && f.AlbumId == albumId), It.IsAny<CancellationToken>())).ReturnsAsync(songs);

    private static AlbumItem Album(long id, string title, string? artist, int? year, int songs, string? artwork) =>
        new(id, title, artist, year, songs, artwork);

    private static SongItem Song(long id, string path, string title, int? track, TimeSpan? duration = null) => new(
        id, TrackLocation.LocalFile(path), title, "The Night Cats", "Black Fur", 1, track, duration ?? TimeSpan.FromSeconds(242), null,
        title.ToUpperInvariant());

    [Fact]
    public void Constructor_StartsEmptyAndNotLoaded()
    {
        var sut = CreateSut();

        Assert.Empty(sut.Albums);
        Assert.False(sut.IsEmpty);
        Assert.Null(sut.SelectedAlbum);
        _catalog.Verify(c => c.GetAlbumsAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoadAsync_ShowsTheAlbumsInTheOrderOfTheCatalog()
    {
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(["Black Fur", "Understory"], sut.Albums.Select(row => row.Title));
        Assert.Equal(["black.jpg", null], sut.Albums.Select(row => row.ArtworkPath));
        Assert.False(sut.IsEmpty);
    }

    [Theory]
    [InlineData("The Night Cats", 3, "The Night Cats · 3 songs")]
    [InlineData("The Night Cats", 1, "The Night Cats · 1 song")]
    [InlineData(null, 2, "2 songs")]
    public async Task LoadAsync_AlbumRow_ShowsArtistAndSongCount(string? artist, int songs, string expected)
    {
        SetAlbums(Album(1, "Black Fur", artist, null, songs, null));
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(expected, Assert.Single(sut.Albums).Subtitle);
    }

    [Fact]
    public async Task LoadAsync_NoAlbums_IsEmpty()
    {
        SetAlbums();
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.True(sut.IsEmpty);
    }

    [Fact]
    public async Task LoadAsync_Failing_KeepsTheListAndReportsTheError()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        _catalog.Setup(c => c.GetAlbumsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("locked"));

        await sut.LoadAsync();

        Assert.Equal(2, sut.Albums.Count);
        Assert.Contains("locked", sut.ErrorMessage);
    }

    [Fact]
    public async Task EnsureLoadedAsync_LoadsOnlyTheFirstTime()
    {
        var sut = CreateSut();

        await sut.EnsureLoadedAsync();
        await sut.EnsureLoadedAsync();

        _catalog.Verify(c => c.GetAlbumsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LibraryChanged_ReloadsTheAlbums()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        SetAlbums(Album(3, "Other", null, null, 1, null));

        _scanner.Raise(s => s.LibraryChanged += null, EventArgs.Empty);

        Assert.Equal(["Other"], sut.Albums.Select(row => row.Title));
    }

    [Fact]
    public async Task OpenCommand_ShowsTheDetailOfTheAlbum()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        var detail = Assert.IsType<AlbumDetail>(sut.SelectedAlbum);
        Assert.Equal("Black Fur", detail.Title);
        Assert.Equal("The Night Cats", detail.Artist);
        Assert.Equal("black.jpg", detail.ArtworkPath);
        Assert.Equal(["Midnight Prowl", "Black Fur"], detail.Songs.Select(row => row.Title));
    }

    [Fact]
    public async Task OpenCommand_SongsShowTheirTrackNumber()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        Assert.Equal(["1", "2"], sut.SelectedAlbum!.Songs.Select(row => row.TrackText));
    }

    [Fact]
    public async Task OpenCommand_ShowsYearSongCountAndTotalDuration()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        Assert.Equal("1999 · 2 songs · 8:04", sut.SelectedAlbum!.Summary);
    }

    [Fact]
    public async Task OpenCommand_AlbumWithoutArtistNorYear_ShowsEmptyArtistAndOnlyTheRest()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Albums[1]);

        Assert.Equal(string.Empty, sut.SelectedAlbum!.Artist);
        Assert.Equal("1 song · 4:02", sut.SelectedAlbum.Summary);
    }

    [Fact]
    public async Task OpenCommand_TotalDurationOfAnHourOrMore_ShowsHours()
    {
        SetSongs(1, Song(10, FirstPath, "Long", track: 1, duration: TimeSpan.FromMinutes(75)));
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        Assert.Equal("1999 · 1 song · 1:15:00", sut.SelectedAlbum!.Summary);
    }

    [Fact]
    public async Task OpenCommand_Failing_KeepsTheListAndReportsTheError()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        _catalog.Setup(c => c.GetSongsAsync(It.IsAny<SongFilter?>(), It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("locked"));

        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        Assert.Null(sut.SelectedAlbum);
        Assert.Contains("locked", sut.ErrorMessage);
    }

    [Fact]
    public async Task OpenCommand_WhileAnotherAlbumIsLoading_ShowsTheLastOneAsked()
    {
        var slow = new TaskCompletionSource<IReadOnlyList<SongItem>>();
        _catalog.Setup(c => c.GetSongsAsync(It.Is<SongFilter?>(f => f!.AlbumId == 1), It.IsAny<CancellationToken>())).Returns(slow.Task);
        var sut = CreateSut();
        await sut.LoadAsync();

        var first = sut.OpenCommand.ExecuteAsync(sut.Albums[0]);
        await sut.OpenCommand.ExecuteAsync(sut.Albums[1]);
        slow.SetResult([Song(10, FirstPath, "Midnight Prowl", track: 1)]);
        await first;

        Assert.Equal("Understory", sut.SelectedAlbum!.Title);
    }

    [Fact]
    public async Task CloseCommand_ReturnsToTheAlbums()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        sut.CloseCommand.Execute(null);

        Assert.Null(sut.SelectedAlbum);
    }

    [Fact]
    public async Task CloseCommand_WhileTheAlbumIsLoading_DoesNotShowItAfterwards()
    {
        var slow = new TaskCompletionSource<IReadOnlyList<SongItem>>();
        _catalog.Setup(c => c.GetSongsAsync(It.IsAny<SongFilter?>(), It.IsAny<CancellationToken>())).Returns(slow.Task);
        var sut = CreateSut();
        await sut.LoadAsync();
        var opening = sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        sut.CloseCommand.Execute(null);
        slow.SetResult([]);
        await opening;

        Assert.Null(sut.SelectedAlbum);
    }

    [Fact]
    public async Task LibraryChanged_WithAnAlbumOpen_RefreshesItsSongs()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);
        SetSongs(1, Song(10, FirstPath, "Midnight Prowl", track: 1));

        _scanner.Raise(s => s.LibraryChanged += null, EventArgs.Empty);
        await Task.Yield();

        Assert.Equal(["Midnight Prowl"], sut.SelectedAlbum!.Songs.Select(row => row.Title));
    }

    [Fact]
    public async Task LibraryChanged_WhenTheOpenAlbumIsGone_ReturnsToTheAlbums()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);
        SetAlbums(Album(2, "Understory", null, null, 1, null));

        _scanner.Raise(s => s.LibraryChanged += null, EventArgs.Empty);
        await Task.Yield();

        Assert.Null(sut.SelectedAlbum);
    }

    [Fact]
    public async Task PlayCommand_PlaysTheFileOfTheSong()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        await sut.PlayCommand.ExecuteAsync(sut.SelectedAlbum!.Songs[1]);

        Assert.Equal(SecondPath, _player.CurrentFilePath);
    }

    [Fact]
    public async Task PlayCommand_NullRow_DoesNothing()
    {
        var sut = CreateSut();

        await sut.PlayCommand.ExecuteAsync(null);

        Assert.Null(_player.CurrentFilePath);
    }

    [Fact]
    public async Task OpenCommand_MarksTheSongBeingPlayed()
    {
        await _player.PlayFileAsync(SecondPath);
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        Assert.Equal([false, true], sut.SelectedAlbum!.Songs.Select(row => row.IsPlaying));
    }

    [Fact]
    public async Task PlayerChangingTrack_MovesTheMarkInTheOpenAlbum()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        await sut.OpenCommand.ExecuteAsync(sut.Albums[0]);

        await _player.PlayFileAsync(FirstPath);
        Assert.Equal([true, false], sut.SelectedAlbum!.Songs.Select(row => row.IsPlaying));

        await _player.PlayFileAsync(SecondPath);
        Assert.Equal([false, true], sut.SelectedAlbum.Songs.Select(row => row.IsPlaying));
    }
}
