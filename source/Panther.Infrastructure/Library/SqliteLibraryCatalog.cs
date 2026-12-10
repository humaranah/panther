using Microsoft.Data.Sqlite;
using Panther.Core.Library;

namespace Panther.Infrastructure.Library;

public sealed class SqliteLibraryCatalog(LibraryDatabase database) : ILibraryCatalog
{
    public Task<IReadOnlyList<SongItem>> GetSongsAsync(SongFilter? filter = null, CancellationToken cancellationToken = default)
    {
        filter ??= new SongFilter();
        List<string> conditions = ["t.is_missing = 0"];
        List<(string, object?)> parameters = [];

        void Where(string condition, string name, object? value)
        {
            if (value is not null)
            {
                conditions.Add(condition);
                parameters.Add((name, value));
            }
        }

        Where("t.album_id = $album", "$album", filter.AlbumId);
        Where("t.id IN (SELECT track_id FROM artist_tracks WHERE artist_id = $artist)", "$artist", filter.ArtistId);
        Where("t.id IN (SELECT track_id FROM track_genres WHERE genre_id = $genre)", "$genre", filter.GenreId);
        Where("t.id IN (SELECT rowid FROM tracks_fts WHERE tracks_fts MATCH $search)", "$search", ToMatchQuery(filter.Search));

        var order = filter.AlbumId is null ? "t.sort_key" : "t.disc_number, t.track_number, t.sort_key";

        return QueryAsync(
            $"""
            SELECT t.id, t.source, t.uri, t.title, t.artist_display, al.title, t.disc_number, t.track_number, t.duration_ms, w.path, t.sort_key
              FROM tracks t
              LEFT JOIN albums al ON al.id = t.album_id
              LEFT JOIN artwork w ON w.id = t.artwork_id
             WHERE {string.Join(" AND ", conditions)}
             ORDER BY {order}, t.id
            """,
            row => new SongItem(
                row.GetInt64(0),
                new TrackLocation((TrackSourceKind)row.GetInt32(1), row.GetString(2)),
                row.GetString(3),
                row.GetString(4),
                Text(row, 5),
                Number(row, 6),
                Number(row, 7),
                TimeSpan.FromMilliseconds(row.GetInt64(8)),
                Text(row, 9),
                row.GetString(10)),
            cancellationToken,
            [.. parameters]);
    }

    public Task<IReadOnlyList<AlbumItem>> GetAlbumsAsync(CancellationToken cancellationToken = default) => QueryAsync(
        """
        SELECT al.id, al.title, ar.name, MIN(t.year), COUNT(*),
               (SELECT w.path
                  FROM tracks c JOIN artwork w ON w.id = c.artwork_id
                 WHERE c.album_id = al.id AND c.is_missing = 0
                 ORDER BY c.disc_number, c.track_number
                 LIMIT 1)
          FROM albums al
          JOIN tracks t ON t.album_id = al.id AND t.is_missing = 0
          LEFT JOIN artists ar ON ar.id = al.artist_id
         GROUP BY al.id
         ORDER BY al.sort_key, ar.sort_key, al.id
        """,
        row => new AlbumItem(row.GetInt64(0), row.GetString(1), Text(row, 2), Number(row, 3), row.GetInt32(4), Text(row, 5)),
        cancellationToken);

    public Task<IReadOnlyList<ArtistItem>> GetArtistsAsync(CancellationToken cancellationToken = default) => QueryAsync(
        """
        SELECT ar.id, ar.name, COUNT(DISTINCT at.album_id), COUNT(*)
          FROM artists ar JOIN artist_tracks at ON at.artist_id = ar.id
         GROUP BY ar.id
         ORDER BY ar.sort_key, ar.id
        """,
        row => new ArtistItem(row.GetInt64(0), row.GetString(1), row.GetInt32(2), row.GetInt32(3)),
        cancellationToken);

    public Task<IReadOnlyList<GenreItem>> GetGenresAsync(CancellationToken cancellationToken = default) => QueryAsync(
        """
        SELECT g.id, g.name, COUNT(*)
          FROM genres g
          JOIN track_genres tg ON tg.genre_id = g.id
          JOIN tracks t ON t.id = tg.track_id AND t.is_missing = 0
         GROUP BY g.id
         ORDER BY g.sort_key, g.id
        """,
        row => new GenreItem(row.GetInt64(0), row.GetString(1), row.GetInt32(2)),
        cancellationToken);

    private Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        Func<SqliteDataReader, T> map,
        CancellationToken cancellationToken,
        params (string, object?)[] parameters) => database.RunAsync(
            connection =>
            {
                using var session = new SqlSession(connection);
                return session.Query(sql, map, parameters);
            },
            cancellationToken);

    // Each word is quoted, so what the user types is never read as FTS query syntax.
    private static string? ToMatchQuery(string? search) =>
        search?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) is { Length: > 0 } words
            ? string.Join(' ', words.Select(word => $"\"{word.Replace("\"", "\"\"")}\"*"))
            : null;

    private static string? Text(SqliteDataReader row, int column) => row.IsDBNull(column) ? null : row.GetString(column);

    private static int? Number(SqliteDataReader row, int column) => row.IsDBNull(column) ? null : row.GetInt32(column);
}
