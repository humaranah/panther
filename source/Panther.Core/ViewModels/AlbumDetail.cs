using Panther.Core.Library;

namespace Panther.Core.ViewModels;

/// <summary>An open album: what its header shows, and its songs in disc and track order.</summary>
public sealed class AlbumDetail(AlbumItem album, IReadOnlyList<SongRow> songs)
{
    public AlbumItem Album { get; } = album;

    public string Title => Album.Title;

    /// <summary>The album artist, or an empty text if unknown.</summary>
    public string Artist => Album.Artist ?? string.Empty;

    /// <summary>Image file with the cover of the album, or null if it has none.</summary>
    public string? ArtworkPath => Album.ArtworkPath;

    public IReadOnlyList<SongRow> Songs { get; } = songs;

    /// <summary>The year (if known), the number of songs and their total duration, as "1999 · 3 songs · 12:34".</summary>
    public string Summary { get; } = string.Join(
        " · ",
        new[]
        {
            album.Year?.ToString(),
            AlbumRow.SongCount(songs.Count),
            DurationFormat.Format(TimeSpan.FromTicks(songs.Sum(row => row.Song.Duration.Ticks))),
        }.OfType<string>());
}
