using System.Globalization;
using MeetYourPassword.Application.Exceptions;
using Microsoft.Data.Sqlite;

namespace MeetYourPassword.Infrastructure.Persistence;

/// <summary>Opens the SQLite vault file and creates or upgrades its schema.</summary>
public sealed class VaultDatabase
{
    public const int SchemaVersion = 3;

    private readonly string _filePath;
    private readonly string _connectionString;

    public VaultDatabase(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = Path.GetFullPath(filePath);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = _filePath, Pooling = false }.ToString();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();

            command.CommandText = "PRAGMA user_version;";
            var version = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);

            if (version > SchemaVersion)
            {
                throw new VaultStorageException("The vault was created by a newer version of the application.");
            }

            if (version == SchemaVersion)
            {
                return;
            }

            // Creates the tables as versions 1 and 2 had them, when missing, and then makes the changes of version 3.
            // The same script therefore creates a new vault and upgrades every older one.
            command.CommandText = $"""
                BEGIN IMMEDIATE;
                CREATE TABLE IF NOT EXISTS password_entries (
                    id              TEXT    NOT NULL PRIMARY KEY,
                    description     TEXT    NOT NULL,
                    format_version  INTEGER NOT NULL,
                    kdf_memory_kib  INTEGER NOT NULL,
                    kdf_iterations  INTEGER NOT NULL,
                    kdf_parallelism INTEGER NOT NULL,
                    salt            BLOB    NOT NULL,
                    nonce           BLOB    NOT NULL,
                    tag             BLOB    NOT NULL,
                    cipher_text     BLOB    NOT NULL,
                    created_at_utc  TEXT    NOT NULL,
                    updated_at_utc  TEXT    NOT NULL
                ) STRICT;
                CREATE TABLE IF NOT EXISTS tips (
                    id          TEXT NOT NULL PRIMARY KEY,
                    description TEXT NOT NULL,
                    text        TEXT NOT NULL
                ) STRICT;
                CREATE TABLE folders (
                    id   TEXT NOT NULL PRIMARY KEY,
                    name TEXT NOT NULL
                ) STRICT;
                ALTER TABLE password_entries ADD COLUMN folder_id TEXT NULL REFERENCES folders (id) ON DELETE SET NULL;
                PRAGMA user_version = {SchemaVersion};
                COMMIT;
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is SqliteException or IOException or UnauthorizedAccessException)
        {
            throw new VaultStorageException("The vault could not be opened.", exception);
        }
    }

    /// <summary>Runs one command on its own connection.</summary>
    internal async Task<T> ExecuteAsync<T>(Func<SqliteCommand, Task<T>> action, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            return await action(command);
        }
        catch (SqliteException exception)
        {
            throw new VaultStorageException("The vault could not be read or written.", exception);
        }
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();

            // secure_delete overwrites deleted data with zeros, so replaced secrets do not linger in the file.
            // foreign_keys makes deleting a folder take its entries out of it.
            command.CommandText = "PRAGMA secure_delete = ON; PRAGMA foreign_keys = ON;";
            await command.ExecuteNonQueryAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
