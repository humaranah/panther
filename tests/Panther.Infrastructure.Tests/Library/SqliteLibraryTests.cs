using Microsoft.Data.Sqlite;
using Panther.Core.Library;
using Panther.Infrastructure.Library;

namespace Panther.Infrastructure.Tests.Library;

public sealed class SqliteLibraryTests : IAsyncLifetime
{
    private readonly string _directory = Directory.CreateTempSubdirectory("panther-db-").FullName;
    private SqliteLibraryCatalog _catalog = null!;
    private SqliteLibraryIndex _index = null!;
    private SqliteMusicFolderStore _folders = null!;
    private long _folderId;

    public async Task InitializeAsync()
    {
        var database = CreateDatabase();
        _catalog = new SqliteLibraryCatalog(database);
        _index = new SqliteLibraryIndex(database, new FileArtworkStore(Path.Combine(_directory, "artwork")));
        _folders = new SqliteMusicFolderStore(database);
        _folderId = (await _folders.AddFolderAsync(_directory)).Id;
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_directory, recursive: true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task SaveAsync_Track_IsListedAfterReopening()
    {
        var track = Track("a.flac", "Midnight Prowl", "Nine Lives", ["The Night Cats", "Guest"], number: 3, disc: 1);
        await Save(track);

        var song = Assert.Single(await new SqliteLibraryCatalog(CreateDatabase()).GetSongsAsync());

        Assert.Equal(
            new SongItem(song.Id, track.Location, "Midnight Prowl", "The Night Cats, Guest", "Nine Lives", 1, 3, TimeSpan.FromSeconds(90), null, "MIDNIGHT PROWL"),
            song);
    }

    [Fact]
    public async Task SaveAsync_SameLocationAgain_UpdatesKeepingIdAndDateAdded()
    {
        await Save(Track("a.flac", "Old", "Old Album", ["Old Artist"]));
        var id = (await _catalog.GetSongsAsync()).Single().Id;
        var added = Scalar("SELECT date_added_utc FROM track_stats");

        await Save(Track("a.flac", "New", "New Album", ["New Artist"]));

        var song = Assert.Single(await _catalog.GetSongsAsync());
        Assert.Equal((id, "New", "New Artist"), (song.Id, song.Title, song.Artist));
        Assert.Equal(added, Scalar("SELECT date_added_utc FROM track_stats"));
        Assert.Equal("New Album", Assert.Single(await _catalog.GetAlbumsAsync()).Title);
        Assert.Equal("New Artist", Assert.Single(await _catalog.GetArtistsAsync()).Name);
    }

    [Fact]
    public async Task GetSongsAsync_OrdersByTitleIgnoringAccentsAndSortTag()
    {
        await Save(
            Track("1.flac", "Zeta"),
            Track("2.flac", "Árbol"),
            Track("3.flac", "The Barn", titleSort: "Barn, The"));

        var titles = (await _catalog.GetSongsAsync()).Select(song => song.Title);

        Assert.Equal(["Árbol", "The Barn", "Zeta"], titles);
    }

    [Fact]
    public async Task GetSongsAsync_ByAlbum_UsesDiscAndTrackOrder()
    {
        await Save(
            Track("1.flac", "A", "Album", number: 1, disc: 2),
            Track("2.flac", "B", "Album", number: 2, disc: 1),
            Track("3.flac", "C", "Album", number: 1, disc: 1),
            Track("4.flac", "D", "Other"));
        var album = (await _catalog.GetAlbumsAsync()).Single(a => a.Title == "Album");

        var songs = await _catalog.GetSongsAsync(new SongFilter(AlbumId: album.Id));

        Assert.Equal(["C", "B", "A"], songs.Select(song => song.Title));
    }

    [Theory]
    [InlineData("cancion", "Canción del gato")]
    [InlineData("gat canc", "Canción del gato")]
    [InlineData("rainfor", "Canopy")]
    [InlineData("under", "Canopy")]
    [InlineData("ambient", "Canopy")]
    public async Task GetSongsAsync_Search_MatchesWordBeginningsIgnoringAccents(string search, string expected)
    {
        await Save(
            Track("1.flac", "Canción del gato"),
            Track("2.flac", "Canopy", "Understory", ["Rainforest Unit"], genres: ["Ambient"]));

        var song = Assert.Single(await _catalog.GetSongsAsync(new SongFilter(Search: search)));

        Assert.Equal(expected, song.Title);
    }

    [Theory]
    [InlineData("\"")]
    [InlineData("a AND (")]
    [InlineData("title:x*")]
    public async Task GetSongsAsync_SearchWithQuerySyntax_IsTakenLiterally(string search)
    {
        await Save(Track("1.flac", "Song"));

        Assert.Empty(await _catalog.GetSongsAsync(new SongFilter(Search: search)));
    }

    [Fact]
    public async Task GetAlbumsAsync_GroupsByTitleAndAlbumArtist()
    {
        await Save(
            Track("1.flac", "A", "Greatest Hits", ["Cats"], year: 1998),
            Track("2.flac", "B", "greatest hits", ["CATS"]),
            Track("3.flac", "C", "Greatest Hits", ["Dogs"]),
            Track("4.flac", "D", "Mix", ["X"], compilation: true),
            Track("5.flac", "E", "Mix", ["Y"], compilation: true));

        var albums = await _catalog.GetAlbumsAsync();

        Assert.Equal(
            [("Greatest Hits", "Cats", 2), ("Greatest Hits", "Dogs", 1), ("Mix", AlbumIdentity.VariousArtists, 2)],
            albums.Select(a => (a.Title, a.Artist!, a.SongCount)));
        Assert.Equal(1998, albums[0].Year);
    }

    [Fact]
    public async Task GetArtistsAsync_CountsPerformedAndAlbumArtistTracks()
    {
        await Save(
            Track("1.flac", "A", "One", ["Cats", "Guest"]),
            Track("2.flac", "B", "Two", ["Cats"]),
            Track("3.flac", "C", "Mix", ["Guest"], compilation: true));

        var artists = await _catalog.GetArtistsAsync();

        Assert.Equal(
            [("Cats", 2, 2), ("Guest", 2, 2), (AlbumIdentity.VariousArtists, 1, 1)],
            artists.Select(a => (a.Name, a.AlbumCount, a.SongCount)));
        var guest = artists.Single(a => a.Name == "Guest");
        Assert.Equal(["A", "C"], (await _catalog.GetSongsAsync(new SongFilter(ArtistId: guest.Id))).Select(s => s.Title));
    }

    [Fact]
    public async Task GetGenresAsync_ReturnsSongCounts()
    {
        await Save(Track("1.flac", "A", genres: ["Jazz", "Ambient"]), Track("2.flac", "B", genres: ["jazz"]));

        var genres = await _catalog.GetGenresAsync();

        Assert.Equal([("Ambient", 1), ("Jazz", 2)], genres.Select(g => (g.Name, g.SongCount)));
        Assert.Single(await _catalog.GetSongsAsync(new SongFilter(GenreId: genres[0].Id)));
    }

    [Fact]
    public async Task SaveAsync_SharedCover_IsStoredOnceAndShownByTheAlbum()
    {
        byte[] cover = [1, 2, 3];
        await Save(Track("1.flac", "A", "Album", cover: cover), Track("2.flac", "B", "Album", cover: cover));

        var path = Assert.Single(await _catalog.GetAlbumsAsync()).ArtworkPath!;

        Assert.Equal(cover, File.ReadAllBytes(path));
        Assert.Equal(1L, Scalar("SELECT COUNT(*) FROM artwork"));
    }

    [Fact]
    public async Task GetSongsAsync_ReturnsTheCoverOfEachSong()
    {
        byte[] cover = [1, 2, 3];
        await Save(Track("1.flac", "A", cover: cover), Track("2.flac", "B"));

        var songs = await _catalog.GetSongsAsync();

        Assert.Equal(cover, File.ReadAllBytes(songs.Single(song => song.Title == "A").ArtworkPath!));
        Assert.Null(songs.Single(song => song.Title == "B").ArtworkPath);
    }

    [Fact]
    public async Task MarkMissingAsync_HidesTheTrackUntilItIsSavedAgain()
    {
        var track = Track("1.flac", "A", "Album", ["Cats"], genres: ["Jazz"]);
        await Save(track);

        await _index.MarkMissingAsync([track.Location]);

        Assert.Empty(await _catalog.GetSongsAsync());
        Assert.Empty(await _catalog.GetAlbumsAsync());
        Assert.Empty(await _catalog.GetArtistsAsync());
        Assert.Empty(await _catalog.GetGenresAsync());
        Assert.True((await _index.GetIndexedFilesAsync(_folderId))[track.Location.Uri].IsMissing);
        await Save(track);
        Assert.Single(await _catalog.GetSongsAsync());
    }

    [Fact]
    public async Task GetIndexedFilesAsync_ReturnsTheSavedStamps()
    {
        var track = Track("1.flac", "A");
        await Save(track);

        var files = await _index.GetIndexedFilesAsync(_folderId);

        Assert.Equal(new IndexedFile(track.File!, false), files[track.Location.Uri]);
    }

    [Fact]
    public async Task AddFolderAsync_Twice_KeepsOneFolder()
    {
        var again = await _folders.AddFolderAsync(_directory + Path.DirectorySeparatorChar);

        Assert.Equal(_folderId, again.Id);
        Assert.Single(await _folders.GetFoldersAsync());
    }

    [Fact]
    public async Task RemoveFolderAsync_HidesItsTracksButKeepsThem()
    {
        await Save(Track("1.flac", "A"));

        await _folders.RemoveFolderAsync(_folderId);

        Assert.Empty(await _folders.GetFoldersAsync());
        Assert.Empty(await _catalog.GetSongsAsync());
        Assert.Equal(1L, Scalar("SELECT COUNT(*) FROM track_stats"));
    }

    [Fact]
    public async Task SaveAsync_FailingBatch_SavesNothing()
    {
        var invalid = Track("2.flac", "B") with { File = null };

        await Assert.ThrowsAsync<ArgumentException>(() => Save(Track("1.flac", "A"), invalid));

        Assert.Empty(await _catalog.GetSongsAsync());
    }

    [Fact]
    public async Task GetSongsAsync_DatabaseFromANewerVersion_Throws()
    {
        Scalar("PRAGMA user_version = 999");

        await Assert.ThrowsAsync<NotSupportedException>(
            () => new SqliteLibraryCatalog(CreateDatabase()).GetSongsAsync());
    }

    [Fact]
    public async Task GetLastScanAsync_ReturnsTheLatestOneSet()
    {
        Assert.Null(await _index.GetLastScanAsync());
        var latest = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);

        await _index.SetLastScanAsync(latest.AddDays(-1));
        await _index.SetLastScanAsync(latest);

        var stored = await _index.GetLastScanAsync();
        Assert.Equal(latest, stored);
        Assert.Equal(DateTimeKind.Utc, stored!.Value.Kind);
    }

    [Fact]
    public async Task TryAddDefaultFolderAsync_EmptyLibrary_AddsItOnlyOnce()
    {
        await _folders.RemoveFolderAsync(_folderId);
        var music = Path.Combine(_directory, "Music");

        Assert.True(await _folders.TryAddDefaultFolderAsync(music));
        var added = Assert.Single(await _folders.GetFoldersAsync());
        Assert.Equal(music, added.Path);

        await _folders.RemoveFolderAsync(added.Id);
        Assert.False(await _folders.TryAddDefaultFolderAsync(music));
        Assert.Empty(await _folders.GetFoldersAsync());
    }

    [Fact]
    public async Task TryAddDefaultFolderAsync_LibraryWithFolders_DoesNotAddItEvenLater()
    {
        var music = Path.Combine(_directory, "Music");

        Assert.False(await _folders.TryAddDefaultFolderAsync(music));
        await _folders.RemoveFolderAsync(_folderId);

        Assert.False(await _folders.TryAddDefaultFolderAsync(music));
        Assert.Empty(await _folders.GetFoldersAsync());
    }

    private LibraryDatabase CreateDatabase() => new(Path.Combine(_directory, "library.db"));

    private Task Save(params ScannedTrack[] tracks) => _index.SaveAsync(_folderId, tracks);

    private object? Scalar(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={Path.Combine(_directory, "library.db")}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private ScannedTrack Track(
        string fileName,
        string title,
        string? album = null,
        string[]? artists = null,
        string[]? genres = null,
        int? number = null,
        int? disc = null,
        int? year = null,
        string? titleSort = null,
        bool compilation = false,
        byte[]? cover = null) => new(
            TrackLocation.LocalFile(Path.Combine(_directory, fileName)),
            new TrackTags(title)
            {
                TitleSort = titleSort,
                Album = album,
                Artists = [.. (artists ?? []).Select(name => new ArtistName(name))],
                Genres = genres ?? [],
                TrackNumber = number,
                DiscNumber = disc,
                Year = year,
                IsCompilation = compilation,
            },
            new AudioProperties("FLAC", TimeSpan.FromSeconds(90), 900, 44100, 16, 2),
            new FileStamp(1234, new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)),
            cover);
}
