namespace Panther.Infrastructure.Library;

internal static class LibrarySchema
{
    private const string Version1 = """
        CREATE TABLE music_folders (
            id   INTEGER PRIMARY KEY,
            path TEXT NOT NULL UNIQUE
        );

        CREATE TABLE artists (
            id       INTEGER PRIMARY KEY,
            key      TEXT NOT NULL UNIQUE,
            name     TEXT NOT NULL,
            sort_key TEXT NOT NULL
        );

        CREATE TABLE albums (
            id        INTEGER PRIMARY KEY,
            key       TEXT NOT NULL UNIQUE,
            title     TEXT NOT NULL,
            sort_key  TEXT NOT NULL,
            artist_id INTEGER REFERENCES artists(id)
        );

        CREATE TABLE genres (
            id       INTEGER PRIMARY KEY,
            key      TEXT NOT NULL UNIQUE,
            name     TEXT NOT NULL,
            sort_key TEXT NOT NULL
        );

        CREATE TABLE artwork (
            id   INTEGER PRIMARY KEY,
            path TEXT NOT NULL UNIQUE
        );

        CREATE TABLE tracks (
            id                        INTEGER PRIMARY KEY,
            source                    INTEGER NOT NULL,
            uri                       TEXT NOT NULL,
            folder_id                 INTEGER REFERENCES music_folders(id),
            is_missing                INTEGER NOT NULL DEFAULT 0,
            file_size                 INTEGER,
            file_modified_ticks       INTEGER,
            title                     TEXT NOT NULL,
            sort_key                  TEXT NOT NULL,
            title_sort                TEXT,
            subtitle                  TEXT,
            artist_display            TEXT NOT NULL,
            album_id                  INTEGER REFERENCES albums(id),
            artwork_id                INTEGER REFERENCES artwork(id),
            conductor                 TEXT,
            remixed_by                TEXT,
            year                      INTEGER,
            track_number              INTEGER,
            track_count               INTEGER,
            disc_number               INTEGER,
            disc_count                INTEGER,
            is_compilation            INTEGER NOT NULL,
            release_type              TEXT,
            grouping_name             TEXT,
            comment                   TEXT,
            lyrics                    TEXT,
            bpm                       INTEGER,
            initial_key               TEXT,
            publisher                 TEXT,
            copyright                 TEXT,
            isrc                      TEXT,
            mb_track_id               TEXT,
            mb_release_id             TEXT,
            mb_release_group_id       TEXT,
            mb_artist_id              TEXT,
            mb_release_artist_id      TEXT,
            mb_disc_id                TEXT,
            replaygain_track_gain     REAL,
            replaygain_track_peak     REAL,
            replaygain_album_gain     REAL,
            replaygain_album_peak     REAL,
            codec                     TEXT NOT NULL,
            duration_ms               INTEGER NOT NULL,
            bitrate_kbps              INTEGER,
            sample_rate_hz            INTEGER,
            bits_per_sample           INTEGER,
            channels                  INTEGER,
            UNIQUE (source, uri)
        );

        CREATE INDEX ix_tracks_folder ON tracks(folder_id);
        CREATE INDEX ix_tracks_album ON tracks(album_id, disc_number, track_number);
        CREATE INDEX ix_tracks_sort ON tracks(sort_key) WHERE is_missing = 0;

        -- role: 0 performer, 1 album artist, 2 composer
        CREATE TABLE track_artists (
            track_id  INTEGER NOT NULL REFERENCES tracks(id) ON DELETE CASCADE,
            role      INTEGER NOT NULL,
            position  INTEGER NOT NULL,
            artist_id INTEGER NOT NULL REFERENCES artists(id),
            PRIMARY KEY (track_id, role, position)
        ) WITHOUT ROWID;

        CREATE INDEX ix_track_artists_artist ON track_artists(artist_id, role);

        CREATE TABLE track_genres (
            track_id INTEGER NOT NULL REFERENCES tracks(id) ON DELETE CASCADE,
            genre_id INTEGER NOT NULL REFERENCES genres(id),
            position INTEGER NOT NULL,
            PRIMARY KEY (track_id, genre_id)
        ) WITHOUT ROWID;

        CREATE INDEX ix_track_genres_genre ON track_genres(genre_id);

        -- User data, kept apart so that scanning never overwrites it.
        CREATE TABLE track_stats (
            track_id        INTEGER PRIMARY KEY REFERENCES tracks(id) ON DELETE CASCADE,
            date_added_utc  TEXT NOT NULL,
            play_count      INTEGER NOT NULL DEFAULT 0,
            last_played_utc TEXT,
            is_favorite     INTEGER NOT NULL DEFAULT 0,
            rating          INTEGER
        );

        CREATE VIRTUAL TABLE tracks_fts USING fts5(
            title, artists, album, genres, composers,
            tokenize = 'unicode61 remove_diacritics 2'
        );

        -- The tracks listed under each artist: those they perform and those of their albums.
        CREATE VIEW artist_tracks AS
            SELECT ta.artist_id, t.id AS track_id, t.album_id
              FROM track_artists ta JOIN tracks t ON t.id = ta.track_id
             WHERE ta.role IN (0, 1) AND t.is_missing = 0
             UNION
            SELECT al.artist_id, t.id, t.album_id
              FROM albums al JOIN tracks t ON t.album_id = al.id
             WHERE al.artist_id IS NOT NULL AND t.is_missing = 0;
        """;

    private const string Version2 = """
        CREATE TABLE library_state (
            id              INTEGER PRIMARY KEY CHECK (id = 1),
            last_scan_ticks INTEGER NOT NULL
        );
        """;

    // Things done once per library, which must not be repeated after the user undoes them.
    private const string Version3 = """
        CREATE TABLE completed_setup (
            step TEXT PRIMARY KEY
        ) WITHOUT ROWID;
        """;

    /// <summary>
    /// One script per schema version, applied in order. Never edit a released script: append a new one.
    /// </summary>
    public static IReadOnlyList<string> Migrations { get; } = [Version1, Version2, Version3];
}
