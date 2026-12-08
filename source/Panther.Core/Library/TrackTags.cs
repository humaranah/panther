namespace Panther.Core.Library;

/// <summary>An artist as credited on a track.</summary>
/// <param name="SortName">Name used for ordering ("Beatles, The"), or null to sort by <paramref name="Name"/>.</param>
public sealed record ArtistName(string Name, string? SortName = null);

/// <summary>Loudness information stored in the tags. It is informative only: playback never applies it.</summary>
public sealed record ReplayGain(double? TrackGainDb, double? TrackPeak, double? AlbumGainDb, double? AlbumPeak);

public sealed record MusicBrainzIds(
    string? TrackId = null,
    string? ReleaseId = null,
    string? ReleaseGroupId = null,
    string? ArtistId = null,
    string? ReleaseArtistId = null,
    string? DiscId = null);

/// <summary>Descriptive tags of a track. Absent values are null or empty lists.</summary>
public sealed record TrackTags(string Title)
{
    public string? TitleSort { get; init; }
    public string? Subtitle { get; init; }
    public string? Album { get; init; }
    public string? AlbumSort { get; init; }
    public IReadOnlyList<ArtistName> Artists { get; init; } = [];
    public IReadOnlyList<ArtistName> AlbumArtists { get; init; } = [];
    public IReadOnlyList<ArtistName> Composers { get; init; } = [];
    public IReadOnlyList<string> Genres { get; init; } = [];
    public string? Conductor { get; init; }
    public string? RemixedBy { get; init; }
    public int? Year { get; init; }
    public int? TrackNumber { get; init; }
    public int? TrackCount { get; init; }
    public int? DiscNumber { get; init; }
    public int? DiscCount { get; init; }
    public bool IsCompilation { get; init; }
    public string? ReleaseType { get; init; }
    public string? Grouping { get; init; }
    public string? Comment { get; init; }
    public string? Lyrics { get; init; }
    public int? Bpm { get; init; }
    public string? InitialKey { get; init; }
    public string? Publisher { get; init; }
    public string? Copyright { get; init; }
    public string? Isrc { get; init; }
    public MusicBrainzIds MusicBrainz { get; init; } = new();
    public ReplayGain? ReplayGain { get; init; }
}
