namespace Panther.Core.Library;

public interface IMusicFolderStore
{
    Task<IReadOnlyList<MusicFolder>> GetFoldersAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a folder, or returns the existing one if it was already added.</summary>
    Task<MusicFolder> AddFolderAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets up the library with a folder the first time only, and only if it has none, so a folder
    /// the user removes does not come back. Returns whether the folder was added.
    /// </summary>
    Task<bool> TryAddDefaultFolderAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Removes a folder. Its tracks are marked as missing, so adding it again restores them.</summary>
    Task RemoveFolderAsync(long folderId, CancellationToken cancellationToken = default);
}
