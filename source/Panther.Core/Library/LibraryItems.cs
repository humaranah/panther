namespace Panther.Core.Library;

/// <summary>A row of a song list. It only holds what lists show, so large libraries stay light.</summary>
/// <param name="ArtworkPath">Image file with the cover of the song, or null if it has none.</param>
/// <param name="SortKey">What the song list is ordered by: the title, or its sort tag, without case or accents.</param>
public sealed record SongItem(
    long Id,
    TrackLocation Location,
    string Title,
    string Artist,
    string? Album,
    int? DiscNumber,
    int? TrackNumber,
    TimeSpan Duration,
    string? ArtworkPath,
    string SortKey);

/// <param name="Artist">The album artist, or null if unknown.</param>
/// <param name="ArtworkPath">Image file with the cover of the album, or null if none of its tracks has one.</param>
public sealed record AlbumItem(long Id, string Title, string? Artist, int? Year, int SongCount, string? ArtworkPath);

public sealed record ArtistItem(long Id, string Name, int AlbumCount, int SongCount);

public sealed record GenreItem(long Id, string Name, int SongCount);

/// <summary>Restricts a song list. All the criteria that are set must match.</summary>
/// <param name="Search">Words (or word beginnings) to find in the title, artists, album, genres or composers.</param>
public sealed record SongFilter(long? AlbumId = null, long? ArtistId = null, long? GenreId = null, string? Search = null);

public sealed record MusicFolder(long Id, string Path);

/// <summary>What the library already knows about a file, to decide whether to read it again.</summary>
public sealed record IndexedFile(FileStamp File, bool IsMissing);
