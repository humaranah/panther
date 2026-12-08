namespace Panther.Core.Library;

/// <summary>Where a track comes from. Streaming providers will add their own values.</summary>
public enum TrackSourceKind
{
    Local,
}

/// <summary>Identifies a track within its source.</summary>
/// <param name="Uri">The full file path for local tracks, or the provider's own identifier.</param>
public sealed record TrackLocation(TrackSourceKind Source, string Uri)
{
    public static TrackLocation LocalFile(string filePath) => new(TrackSourceKind.Local, Path.GetFullPath(filePath));
}
