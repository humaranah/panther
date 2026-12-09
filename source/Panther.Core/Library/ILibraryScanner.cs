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
    /// Brings the library up to date with the music folders, reading only new or changed files.
    /// Cancelling keeps what was already saved.
    /// </summary>
    Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default);
}
