namespace Panther.Core.Library;

public interface IMusicFolderStore
{
    Task<IReadOnlyList<MusicFolder>> GetFoldersAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a folder, or returns the existing one if it was already added.</summary>
    Task<MusicFolder> AddFolderAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Removes a folder. Its tracks are marked as missing, so adding it again restores them.</summary>
    Task RemoveFolderAsync(long folderId, CancellationToken cancellationToken = default);
}
