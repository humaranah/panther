using Panther.Core.Library;

namespace Panther.Core.ViewModels;

/// <summary>A tile of the album grid: the text it shows under the cover.</summary>
public sealed class AlbumRow(AlbumItem album)
{
    public AlbumItem Album { get; } = album;

    public string Title => Album.Title;

    /// <summary>Image file with the cover of the album, or null if it has none.</summary>
    public string? ArtworkPath => Album.ArtworkPath;

    /// <summary>The album artist and the number of songs, or only the songs when the artist is unknown.</summary>
    public string Subtitle { get; } = album.Artist is { Length: > 0 } artist
        ? $"{artist} · {SongCount(album.SongCount)}"
        : SongCount(album.SongCount);

    internal static string SongCount(int count) => count == 1 ? "1 song" : $"{count} songs";
}
