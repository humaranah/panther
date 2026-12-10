using Moq;
using Panther.Core.Audio.Abstractions;
using Panther.Core.Library;
using Panther.Core.Services;
using Panther.Core.Tests.Fakes;
using Panther.Core.ViewModels;

namespace Panther.Core.Tests.ViewModels;

public class SongsViewModelTests
{
    private static readonly string FirstPath = Path.GetFullPath("first.flac");
    private static readonly string SecondPath = Path.GetFullPath("second.mp3");

    private readonly Mock<ILibraryCatalog> _catalog = new();
    private readonly Mock<ILibraryScanner> _scanner = new();
    private readonly Mock<IAudioPlayer> _audio = new();
    private readonly PlayerViewModel _player;

    public SongsViewModelTests()
    {
        _audio.SetupGet(p => p.Volume).Returns(1.0);
        _player = new PlayerViewModel(_audio.Object, Mock.Of<ITrackMetadataReader>(m => m.Read(It.IsAny<string>()) == new TrackMetadata("T", "A", "B")), new ImmediateDispatcher());
        SetSongs(Song(1, FirstPath, "First", track: 1), Song(2, SecondPath, "Second", track: null, artwork: "cover.jpg"));
    }

    private SongsViewModel CreateSut() => new(_catalog.Object, _scanner.Object, _player, new ImmediateDispatcher());

    private void SetSongs(params SongItem[] songs) =>
        _catalog.Setup(c => c.GetSongsAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync(songs);

    private static SongItem Song(long id, string path, string title, int? track = null, string? artwork = null, string? sortKey = null) => new(
        id, TrackLocation.LocalFile(path), title, "The Night Cats", "Black Fur", 1, track, TimeSpan.FromSeconds(242), artwork,
        sortKey ?? title.ToUpperInvariant());

    [Fact]
    public void Constructor_StartsEmptyAndNotLoaded()
    {
        var sut = CreateSut();

        Assert.Empty(sut.Songs);
        Assert.False(sut.IsEmpty);
        _catalog.Verify(c => c.GetSongsAsync(It.IsAny<SongFilter?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoadAsync_ShowsTheSongsInTheOrderOfTheCatalog()
    {
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(["First", "Second"], sut.Songs.Select(row => row.Title));
        Assert.Equal([null, "cover.jpg"], sut.Songs.Select(row => row.ArtworkPath));
        Assert.False(sut.IsEmpty);
    }

    [Fact]
    public async Task LoadAsync_GroupsTheSongsByInitialKeepingTheirOrder()
    {
        SetSongs(
            Song(1, Path.GetFullPath("1.flac"), "01 Intro"),
            Song(2, Path.GetFullPath("2.flac"), "Acid"),
            Song(3, Path.GetFullPath("3.flac"), "Amber"),
            Song(4, Path.GetFullPath("4.flac"), "Black"),
            Song(5, Path.GetFullPath("5.flac"), "[Outro]"));
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(["#", "A", "B"], sut.SongGroups.Select(group => group.Key));
        Assert.Equal([["01 Intro", "[Outro]"], ["Acid", "Amber"], ["Black"]], sut.SongGroups.Select(group => group.Select(row => row.Title)));
    }

    [Fact]
    public async Task LoadAsync_SongWithSortTag_IsGroupedByTheSortTag()
    {
        SetSongs(Song(1, FirstPath, "The Night Cats", sortKey: "NIGHT CATS, THE"));
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal("N", Assert.Single(sut.SongGroups).Key);
    }

    [Fact]
    public async Task LoadAsync_GroupsShareTheRowsOfTheList()
    {
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal(sut.Songs, sut.SongGroups.SelectMany(group => group));
    }

    [Fact]
    public async Task LoadAsync_NoSongs_HasNoGroups()
    {
        SetSongs();
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Empty(sut.SongGroups);
    }

    [Fact]
    public async Task LoadAsync_NoSongs_IsEmpty()
    {
        SetSongs();
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.True(sut.IsEmpty);
    }

    [Fact]
    public async Task LoadAsync_Failing_KeepsTheListAndReportsTheError()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        _catalog.Setup(c => c.GetSongsAsync(null, It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("locked"));

        await sut.LoadAsync();

        Assert.Equal(2, sut.Songs.Count);
        Assert.Contains("locked", sut.ErrorMessage);
    }

    [Fact]
    public async Task LoadAsync_AfterAFailure_ClearsTheError()
    {
        _catalog.Setup(c => c.GetSongsAsync(null, It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("locked"));
        var sut = CreateSut();
        await sut.LoadAsync();
        SetSongs(Song(1, FirstPath, "First"));

        await sut.LoadAsync();

        Assert.Null(sut.ErrorMessage);
    }

    [Fact]
    public async Task EnsureLoadedAsync_LoadsOnlyTheFirstTime()
    {
        var sut = CreateSut();

        await sut.EnsureLoadedAsync();
        await sut.EnsureLoadedAsync();

        _catalog.Verify(c => c.GetSongsAsync(It.IsAny<SongFilter?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnsureLoadedAsync_WhileLoading_DoesNotLoadAgain()
    {
        var release = new TaskCompletionSource<IReadOnlyList<SongItem>>();
        _catalog.Setup(c => c.GetSongsAsync(null, It.IsAny<CancellationToken>())).Returns(release.Task);
        var sut = CreateSut();

        var first = sut.EnsureLoadedAsync();
        var second = sut.EnsureLoadedAsync();
        release.SetResult([Song(1, FirstPath, "First")]);
        await Task.WhenAll(first, second);

        _catalog.Verify(c => c.GetSongsAsync(It.IsAny<SongFilter?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnsureLoadedAsync_AfterAFailedLoad_TriesAgain()
    {
        _catalog.SetupSequence(c => c.GetSongsAsync(null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("locked"))
            .ReturnsAsync([Song(1, FirstPath, "First")]);
        var sut = CreateSut();

        await sut.EnsureLoadedAsync();
        await sut.EnsureLoadedAsync();

        Assert.Single(sut.Songs);
    }

    [Fact]
    public async Task LibraryChanged_ReloadsTheSongs()
    {
        var sut = CreateSut();
        await sut.LoadAsync();
        SetSongs(Song(1, FirstPath, "First"), Song(2, SecondPath, "Second"), Song(3, Path.GetFullPath("third.wav"), "Third"));

        _scanner.Raise(s => s.LibraryChanged += null, EventArgs.Empty);

        await Eventually(() => sut.Songs.Count == 3);
    }

    [Fact]
    public async Task PlayCommand_LocalSong_PlaysItsFile()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await sut.PlayCommand.ExecuteAsync(sut.Songs[1]);

        _audio.Verify(p => p.PlayAsync(SecondPath, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PlayCommand_NoSong_DoesNothing()
    {
        var sut = CreateSut();

        await sut.PlayCommand.ExecuteAsync(null);

        _audio.Verify(p => p.PlayAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PlayingSong_IsMarkedAndTheMarkMovesWithPlayback()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await _player.PlayFileAsync(FirstPath);
        Assert.Equal([true, false], sut.Songs.Select(row => row.IsPlaying));

        await _player.PlayFileAsync(SecondPath);
        Assert.Equal([false, true], sut.Songs.Select(row => row.IsPlaying));
    }

    [Fact]
    public async Task PlayingSong_PlayedBeforeLoading_IsMarkedOnceLoaded()
    {
        await _player.PlayFileAsync(SecondPath);
        var sut = CreateSut();

        await sut.LoadAsync();

        Assert.Equal([false, true], sut.Songs.Select(row => row.IsPlaying));
    }

    [Fact]
    public async Task PlayingSong_NotInTheLibrary_MarksNothing()
    {
        var sut = CreateSut();
        await sut.LoadAsync();

        await _player.PlayFileAsync(Path.GetFullPath("elsewhere.wav"));

        Assert.DoesNotContain(sut.Songs, row => row.IsPlaying);
    }

    public static TheoryData<TimeSpan, string> Durations => new()
    {
        { TimeSpan.Zero, "0:00" },
        { TimeSpan.FromSeconds(7), "0:07" },
        { TimeSpan.FromSeconds(242), "4:02" },
        { TimeSpan.FromMilliseconds(242_900), "4:02" },
        { TimeSpan.FromMinutes(75) + TimeSpan.FromSeconds(9), "1:15:09" },
    };

    [Theory]
    [MemberData(nameof(Durations))]
    public void SongRow_DurationText_UsesMinutesAndSeconds(TimeSpan duration, string expected)
    {
        var row = new SongRow(Song(1, FirstPath, "First") with { Duration = duration });

        Assert.Equal(expected, row.DurationText);
    }

    [Fact]
    public void SongRow_WithoutAlbum_ShowsAnEmptyAlbum()
    {
        var row = new SongRow(Song(1, FirstPath, "First") with { Album = null });

        Assert.Equal(string.Empty, row.Album);
    }

    private static async Task Eventually(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }
}
