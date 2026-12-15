using CommunityToolkit.Mvvm.ComponentModel;
using Panther.Core.Library;

namespace Panther.Core.ViewModels;

/// <summary>A row of the song list: the text it shows, and whether it is the song being played.</summary>
public sealed partial class SongRow(SongItem song) : ObservableObject
{
    public SongItem Song { get; } = song;

    public string Title => Song.Title;

    public string Artist => Song.Artist;

    public string Album => Song.Album ?? string.Empty;

    /// <summary>The number of the track in its album, or an empty text if it has none.</summary>
    public string TrackText => Song.TrackNumber?.ToString() ?? string.Empty;

    public string DurationText { get; } = DurationFormat.Format(song.Duration);

    /// <summary>Image file with the cover of the song, or null if it has none.</summary>
    public string? ArtworkPath => Song.ArtworkPath;

    [ObservableProperty]
    public partial bool IsPlaying { get; set; }
}
