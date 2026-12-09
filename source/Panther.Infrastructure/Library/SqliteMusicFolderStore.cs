using Panther.Core.Library;

namespace Panther.Infrastructure.Library;

public sealed class SqliteMusicFolderStore(LibraryDatabase database) : IMusicFolderStore
{
    public Task<IReadOnlyList<MusicFolder>> GetFoldersAsync(CancellationToken cancellationToken = default) =>
        database.RunAsync(
            connection =>
            {
                using var session = new SqlSession(connection);
                return Read(session);
            },
            cancellationToken);

    public Task<MusicFolder> AddFolderAsync(string path, CancellationToken cancellationToken = default) =>
        database.WriteAsync(session => Add(session, path), cancellationToken);

    public Task<bool> TryAddDefaultFolderAsync(string path, CancellationToken cancellationToken = default) =>
        database.WriteAsync(
            session =>
            {
                var isFirstTime = session.Execute("INSERT INTO completed_setup (step) VALUES ('default folder') ON CONFLICT DO NOTHING") > 0;

                if (!isFirstTime || Read(session).Count > 0)
                {
                    return false;
                }

                Add(session, path);
                return true;
            },
            cancellationToken);

    public Task RemoveFolderAsync(long folderId, CancellationToken cancellationToken = default) =>
        database.WriteAsync(
            session =>
            {
                session.Execute("UPDATE tracks SET is_missing = 1, folder_id = NULL WHERE folder_id = $id", ("$id", folderId));
                return session.Execute("DELETE FROM music_folders WHERE id = $id", ("$id", folderId));
            },
            cancellationToken);

    private static MusicFolder Add(SqlSession session, string path)
    {
        var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        return Read(session).FirstOrDefault(folder => folder.Path.Equals(fullPath, comparison))
            ?? new MusicFolder(
                session.Id("INSERT INTO music_folders (path) VALUES ($path) RETURNING id", ("$path", fullPath)),
                fullPath);
    }

    private static IReadOnlyList<MusicFolder> Read(SqlSession session) => session.Query(
        "SELECT id, path FROM music_folders ORDER BY path",
        row => new MusicFolder(row.GetInt64(0), row.GetString(1)));
}
