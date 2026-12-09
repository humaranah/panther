namespace Panther.Core.Library;

/// <summary>Keeps the library up to date with the music folders. Used by the scanner.</summary>
public interface ILibraryIndex
{
    /// <summary>The local files of a folder that are already indexed, keyed by their URI.</summary>
    Task<IReadOnlyDictionary<string, IndexedFile>> GetIndexedFilesAsync(long folderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or updates tracks in a single transaction. Updating a track keeps its identity and user
    /// data (date added, play count...) and clears its missing mark.
    /// </summary>
    Task SaveAsync(long folderId, IReadOnlyCollection<ScannedTrack> tracks, CancellationToken cancellationToken = default);

    /// <summary>Hides tracks whose file is gone, without forgetting their user data.</summary>
    Task MarkMissingAsync(IReadOnlyCollection<TrackLocation> locations, CancellationToken cancellationToken = default);

    /// <summary>When the last complete scan finished, or null if there has been none.</summary>
    Task<DateTime?> GetLastScanAsync(CancellationToken cancellationToken = default);

    Task SetLastScanAsync(DateTime utc, CancellationToken cancellationToken = default);
}
