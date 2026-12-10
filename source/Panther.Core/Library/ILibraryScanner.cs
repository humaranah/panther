namespace Panther.Core.Library;

/// <param name="Processed">Files read so far, out of the ones that are new or have changed.</param>
public sealed record ScanProgress(int Processed, int Total);

/// <param name="Missing">Tracks hidden because their file is gone.</param>
/// <param name="FailedFiles">Files that could not be read as audio.</param>
/// <param name="UnavailableFolders">Music folders that could not be accessed.</param>
public sealed record ScanResult(
    int Added,
    int Updated,
    int Missing,
    IReadOnlyList<string> FailedFiles,
    IReadOnlyList<string> UnavailableFolders);

public interface ILibraryScanner
{
    /// <summary>
    /// Raised when a scan has added, updated or hidden tracks, so lists can be reloaded. It is raised once per
    /// scan, also if the scan is cancelled after saving something, and from a background thread.
    /// </summary>
    event EventHandler? LibraryChanged;

    /// <summary>
    /// Brings the library up to date with the music folders, reading only new or changed files.
    /// Cancelling keeps what was already saved.
    /// </summary>
    Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default);
}
