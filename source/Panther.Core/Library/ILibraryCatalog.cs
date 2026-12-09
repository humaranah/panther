namespace Panther.Core.Library;

/// <summary>Browses the library. Missing tracks, and anything left without tracks, are not returned.</summary>
public interface ILibraryCatalog
{
    /// <summary>Songs of an album come in disc and track order; otherwise they are ordered by title.</summary>
    Task<IReadOnlyList<SongItem>> GetSongsAsync(SongFilter? filter = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlbumItem>> GetAlbumsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArtistItem>> GetArtistsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GenreItem>> GetGenresAsync(CancellationToken cancellationToken = default);
}
