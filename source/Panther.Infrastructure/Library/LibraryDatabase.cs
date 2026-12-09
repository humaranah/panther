using Microsoft.Data.Sqlite;

namespace Panther.Infrastructure.Library;

/// <summary>The SQLite file of the library. It is created or upgraded on first use.</summary>
public sealed class LibraryDatabase(string filePath)
{
    private readonly Lock _initialization = new();
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = filePath,
        ForeignKeys = true,
    }.ToString();

    private bool _initialized;

    internal SqliteConnection Open()
    {
        EnsureInitialized();
        return OpenConnection();
    }

    /// <summary>Runs database work off the caller's thread: SQLite calls are synchronous.</summary>
    internal Task<T> RunAsync<T>(Func<SqliteConnection, T> work, CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            using var connection = Open();
            return work(connection);
        },
        cancellationToken);

    /// <summary>Like <see cref="RunAsync{T}"/>, committing everything the work does or nothing.</summary>
    internal Task<T> WriteAsync<T>(Func<SqlSession, T> work, CancellationToken cancellationToken) => RunAsync(
        connection =>
        {
            using var transaction = connection.BeginTransaction();
            using var session = new SqlSession(connection, transaction);
            var result = work(session);
            transaction.Commit();
            return result;
        },
        cancellationToken);

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void EnsureInitialized()
    {
        lock (_initialization)
        {
            if (_initialized)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
            using var connection = OpenConnection();
            Migrate(connection);
            _initialized = true;
        }
    }

    private static void Migrate(SqliteConnection connection)
    {
        using var session = new SqlSession(connection);
        var version = (int)(long)session.Scalar("PRAGMA user_version")!;
        var migrations = LibrarySchema.Migrations;

        if (version > migrations.Count)
        {
            throw new NotSupportedException("The music library was created by a newer version of Panther.");
        }

        // Lets the UI keep reading while a scan writes. Stored in the file, and set outside transactions.
        session.Execute("PRAGMA journal_mode = WAL");

        for (; version < migrations.Count; version++)
        {
            using var transaction = connection.BeginTransaction();
            using var migration = new SqlSession(connection, transaction);
            migration.Execute($"{migrations[version]}\nPRAGMA user_version = {version + 1};");
            transaction.Commit();
        }
    }
}
