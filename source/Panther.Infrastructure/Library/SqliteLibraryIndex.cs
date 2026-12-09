using Panther.Core.Library;

namespace Panther.Infrastructure.Library;

public sealed class SqliteLibraryIndex(LibraryDatabase database, IArtworkStore artwork) : ILibraryIndex
{
    private enum ArtistRole
    {
        Performer = 0,
        AlbumArtist = 1,
        Composer = 2,
    }

    public Task<IReadOnlyDictionary<string, IndexedFile>> GetIndexedFilesAsync(long folderId, CancellationToken cancellationToken = default) =>
        database.RunAsync<IReadOnlyDictionary<string, IndexedFile>>(
            connection =>
            {
                using var session = new SqlSession(connection);
                return session.Query(
                    """
                    SELECT uri, file_size, file_modified_ticks, is_missing
                      FROM tracks
                     WHERE folder_id = $folder AND source = $source
                    """,
                    row => (
                        Uri: row.GetString(0),
                        File: new IndexedFile(
                            new FileStamp(row.GetInt64(1), new DateTime(row.GetInt64(2), DateTimeKind.Utc)),
                            row.GetBoolean(3))),
                    ("$folder", folderId),
                    ("$source", (int)TrackSourceKind.Local))
                    .ToDictionary(item => item.Uri, item => item.File);
            },
            cancellationToken);

    public Task SaveAsync(long folderId, IReadOnlyCollection<ScannedTrack> tracks, CancellationToken cancellationToken = default) =>
        database.WriteAsync(
            session =>
            {
                foreach (var track in tracks)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Save(session, folderId, track);
                }

                return tracks.Count;
            },
            cancellationToken);

    public Task MarkMissingAsync(IReadOnlyCollection<TrackLocation> locations, CancellationToken cancellationToken = default) =>
        database.WriteAsync(
            session => locations.Sum(location => session.Execute(
                "UPDATE tracks SET is_missing = 1 WHERE source = $source AND uri = $uri",
                ("$source", (int)location.Source),
                ("$uri", location.Uri))),
            cancellationToken);

    public Task<DateTime?> GetLastScanAsync(CancellationToken cancellationToken = default) =>
        database.RunAsync<DateTime?>(
            connection =>
            {
                using var session = new SqlSession(connection);
                return session.Scalar("SELECT last_scan_ticks FROM library_state") is long ticks
                    ? new DateTime(ticks, DateTimeKind.Utc)
                    : null;
            },
            cancellationToken);

    public Task SetLastScanAsync(DateTime utc, CancellationToken cancellationToken = default) =>
        database.WriteAsync(
            session => session.Execute(
                """
                INSERT INTO library_state (id, last_scan_ticks) VALUES (1, $ticks)
                ON CONFLICT (id) DO UPDATE SET last_scan_ticks = excluded.last_scan_ticks
                """,
                ("$ticks", utc.Ticks)),
            cancellationToken);

    private void Save(SqlSession session, long folderId, ScannedTrack track)
    {
        if (track.File is not { } file)
        {
            throw new ArgumentException($"'{track.Location.Uri}' has no file information.", nameof(track));
        }

        var id = UpsertTrack(session, folderId, track, file);

        session.Execute(
            "INSERT INTO track_stats (track_id, date_added_utc) VALUES ($id, $now) ON CONFLICT DO NOTHING",
            ("$id", id),
            ("$now", DateTime.UtcNow.ToString("O")));

        SaveArtists(session, id, ArtistRole.Performer, track.Tags.Artists);
        SaveArtists(session, id, ArtistRole.AlbumArtist, track.Tags.AlbumArtists);
        SaveArtists(session, id, ArtistRole.Composer, track.Tags.Composers);
        SaveGenres(session, id, track.Tags.Genres);
        SaveSearchText(session, id, track.Tags);
    }

    private long UpsertTrack(SqlSession session, long folderId, ScannedTrack track, FileStamp file)
    {
        var (location, tags, audio) = (track.Location, track.Tags, track.Audio);
        (string Column, object? Value)[] values =
        [
            ("source", (int)location.Source),
            ("uri", location.Uri),
            ("folder_id", folderId),
            ("is_missing", false),
            ("file_size", file.SizeBytes),
            ("file_modified_ticks", file.LastWriteTimeUtc.Ticks),
            ("title", tags.Title),
            ("sort_key", TextKey.Sort(tags.TitleSort ?? tags.Title)),
            ("title_sort", tags.TitleSort),
            ("subtitle", tags.Subtitle),
            ("artist_display", string.Join(", ", tags.Artists.Select(artist => artist.Name))),
            ("album_id", SaveAlbum(session, tags)),
            ("artwork_id", SaveArtwork(session, track.CoverArt)),
            ("conductor", tags.Conductor),
            ("remixed_by", tags.RemixedBy),
            ("year", tags.Year),
            ("track_number", tags.TrackNumber),
            ("track_count", tags.TrackCount),
            ("disc_number", tags.DiscNumber),
            ("disc_count", tags.DiscCount),
            ("is_compilation", tags.IsCompilation),
            ("release_type", tags.ReleaseType),
            ("grouping_name", tags.Grouping),
            ("comment", tags.Comment),
            ("lyrics", tags.Lyrics),
            ("bpm", tags.Bpm),
            ("initial_key", tags.InitialKey),
            ("publisher", tags.Publisher),
            ("copyright", tags.Copyright),
            ("isrc", tags.Isrc),
            ("mb_track_id", tags.MusicBrainz.TrackId),
            ("mb_release_id", tags.MusicBrainz.ReleaseId),
            ("mb_release_group_id", tags.MusicBrainz.ReleaseGroupId),
            ("mb_artist_id", tags.MusicBrainz.ArtistId),
            ("mb_release_artist_id", tags.MusicBrainz.ReleaseArtistId),
            ("mb_disc_id", tags.MusicBrainz.DiscId),
            ("replaygain_track_gain", tags.ReplayGain?.TrackGainDb),
            ("replaygain_track_peak", tags.ReplayGain?.TrackPeak),
            ("replaygain_album_gain", tags.ReplayGain?.AlbumGainDb),
            ("replaygain_album_peak", tags.ReplayGain?.AlbumPeak),
            ("codec", audio.Codec),
            ("duration_ms", (long)audio.Duration.TotalMilliseconds),
            ("bitrate_kbps", audio.BitrateKbps),
            ("sample_rate_hz", audio.SampleRateHz),
            ("bits_per_sample", audio.BitsPerSample),
            ("channels", audio.Channels),
        ];

        var columns = values.Select(value => value.Column).ToArray();
        var sql = $"""
            INSERT INTO tracks ({string.Join(", ", columns)})
            VALUES ({string.Join(", ", columns.Select(column => "$" + column))})
            ON CONFLICT (source, uri) DO UPDATE SET {string.Join(", ", columns.Select(column => $"{column} = excluded.{column}"))}
            RETURNING id
            """;

        return session.Id(sql, [.. values.Select(value => ("$" + value.Column, value.Value))]);
    }

    private static long? SaveAlbum(SqlSession session, TrackTags tags)
    {
        if (AlbumIdentity.From(tags) is not { } album)
        {
            return null;
        }

        long? artistId = album.Artist is { } artist ? SaveArtist(session, artist) : null;

        return session.Id(
            """
            INSERT INTO albums (key, title, sort_key, artist_id) VALUES ($key, $title, $sort, $artist)
            ON CONFLICT (key) DO UPDATE SET sort_key = CASE WHEN $explicit THEN excluded.sort_key ELSE sort_key END
            RETURNING id
            """,
            ("$key", $"{TextKey.Identity(album.Title)}\u001f{TextKey.Identity(album.Artist?.Name ?? string.Empty)}"),
            ("$title", album.Title),
            ("$sort", TextKey.Sort(tags.AlbumSort ?? album.Title)),
            ("$artist", artistId),
            ("$explicit", tags.AlbumSort is not null));
    }

    private static long SaveArtist(SqlSession session, ArtistName artist) => session.Id(
        """
        INSERT INTO artists (key, name, sort_key) VALUES ($key, $name, $sort)
        ON CONFLICT (key) DO UPDATE SET sort_key = CASE WHEN $explicit THEN excluded.sort_key ELSE sort_key END
        RETURNING id
        """,
        ("$key", TextKey.Identity(artist.Name)),
        ("$name", artist.Name),
        ("$sort", TextKey.Sort(artist.SortName ?? artist.Name)),
        ("$explicit", artist.SortName is not null));

    private long? SaveArtwork(SqlSession session, byte[]? image) => image is null
        ? null
        : session.Id(
            "INSERT INTO artwork (path) VALUES ($path) ON CONFLICT (path) DO UPDATE SET path = excluded.path RETURNING id",
            ("$path", artwork.Save(image)));

    private static void SaveArtists(SqlSession session, long trackId, ArtistRole role, IReadOnlyList<ArtistName> artists)
    {
        session.Execute(
            "DELETE FROM track_artists WHERE track_id = $track AND role = $role",
            ("$track", trackId),
            ("$role", (int)role));

        for (var position = 0; position < artists.Count; position++)
        {
            session.Execute(
                "INSERT INTO track_artists (track_id, role, position, artist_id) VALUES ($track, $role, $position, $artist)",
                ("$track", trackId),
                ("$role", (int)role),
                ("$position", position),
                ("$artist", SaveArtist(session, artists[position])));
        }
    }

    private static void SaveGenres(SqlSession session, long trackId, IReadOnlyList<string> genres)
    {
        session.Execute("DELETE FROM track_genres WHERE track_id = $track", ("$track", trackId));

        for (var position = 0; position < genres.Count; position++)
        {
            var genreId = session.Id(
                """
                INSERT INTO genres (key, name, sort_key) VALUES ($key, $name, $sort)
                ON CONFLICT (key) DO UPDATE SET key = excluded.key
                RETURNING id
                """,
                ("$key", TextKey.Identity(genres[position])),
                ("$name", genres[position]),
                ("$sort", TextKey.Sort(genres[position])));

            session.Execute(
                "INSERT INTO track_genres (track_id, genre_id, position) VALUES ($track, $genre, $position) ON CONFLICT DO NOTHING",
                ("$track", trackId),
                ("$genre", genreId),
                ("$position", position));
        }
    }

    private static void SaveSearchText(SqlSession session, long trackId, TrackTags tags)
    {
        session.Execute("DELETE FROM tracks_fts WHERE rowid = $track", ("$track", trackId));
        session.Execute(
            """
            INSERT INTO tracks_fts (rowid, title, artists, album, genres, composers)
            VALUES ($track, $title, $artists, $album, $genres, $composers)
            """,
            ("$track", trackId),
            ("$title", tags.Title),
            ("$artists", string.Join(", ", tags.Artists.Concat(tags.AlbumArtists).Select(artist => artist.Name))),
            ("$album", tags.Album),
            ("$genres", string.Join(", ", tags.Genres)),
            ("$composers", string.Join(", ", tags.Composers.Select(composer => composer.Name))));
    }
}
