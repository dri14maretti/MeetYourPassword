using System.Globalization;
using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;
using Microsoft.Data.Sqlite;

namespace MeetYourPassword.Infrastructure.Persistence;

public sealed class SqlitePasswordEntryRepository(VaultDatabase database) : IPasswordEntryRepository
{
    private const string SelectSql = """
        SELECT id, description, format_version, kdf_memory_kib, kdf_iterations, kdf_parallelism,
               salt, nonce, tag, cipher_text, created_at_utc, updated_at_utc, folder_id
        FROM password_entries
        """;

    public Task<IReadOnlyList<PasswordEntry>> ListAsync(CancellationToken cancellationToken = default) =>
        database.ExecuteAsync<IReadOnlyList<PasswordEntry>>(
            async command =>
            {
                command.CommandText = $"{SelectSql} ORDER BY created_at_utc;";
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                var entries = new List<PasswordEntry>();

                while (await reader.ReadAsync(cancellationToken))
                {
                    entries.Add(Read(reader));
                }

                return entries;
            },
            cancellationToken);

    public Task<PasswordEntry?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        database.ExecuteAsync(
            async command =>
            {
                command.CommandText = $"{SelectSql} WHERE id = $id;";
                command.Parameters.AddWithValue("$id", Format(id));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
            },
            cancellationToken);

    public Task AddAsync(PasswordEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return database.ExecuteAsync(
            command =>
            {
                command.CommandText = """
                    INSERT INTO password_entries (
                        id, description, format_version, kdf_memory_kib, kdf_iterations, kdf_parallelism,
                        salt, nonce, tag, cipher_text, created_at_utc, updated_at_utc, folder_id)
                    VALUES (
                        $id, $description, $formatVersion, $memoryKiB, $iterations, $parallelism,
                        $salt, $nonce, $tag, $cipherText, $createdAt, $updatedAt, $folderId);
                    """;
                AddMutableParameters(command, entry);
                command.Parameters.AddWithValue("$createdAt", Format(entry.CreatedAtUtc));
                return command.ExecuteNonQueryAsync(cancellationToken);
            },
            cancellationToken);
    }

    public Task<bool> UpdateAsync(PasswordEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return database.ExecuteAsync(
            async command =>
            {
                command.CommandText = """
                    UPDATE password_entries
                    SET description = $description, format_version = $formatVersion, kdf_memory_kib = $memoryKiB,
                        kdf_iterations = $iterations, kdf_parallelism = $parallelism, salt = $salt, nonce = $nonce,
                        tag = $tag, cipher_text = $cipherText, updated_at_utc = $updatedAt,
                        folder_id = $folderId
                    WHERE id = $id;
                    """;
                AddMutableParameters(command, entry);
                return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
            },
            cancellationToken);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        database.ExecuteAsync(
            async command =>
            {
                command.CommandText = "DELETE FROM password_entries WHERE id = $id;";
                command.Parameters.AddWithValue("$id", Format(id));
                return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
            },
            cancellationToken);

    private static void AddMutableParameters(SqliteCommand command, PasswordEntry entry)
    {
        var secret = entry.Secret;
        command.Parameters.AddWithValue("$id", Format(entry.Id));
        command.Parameters.AddWithValue("$description", entry.Description);
        command.Parameters.AddWithValue("$formatVersion", secret.FormatVersion);
        command.Parameters.AddWithValue("$memoryKiB", secret.KeyDerivation.MemoryKiB);
        command.Parameters.AddWithValue("$iterations", secret.KeyDerivation.Iterations);
        command.Parameters.AddWithValue("$parallelism", secret.KeyDerivation.Parallelism);
        command.Parameters.AddWithValue("$salt", secret.Salt.ToArray());
        command.Parameters.AddWithValue("$nonce", secret.Nonce.ToArray());
        command.Parameters.AddWithValue("$tag", secret.Tag.ToArray());
        command.Parameters.AddWithValue("$cipherText", secret.CipherText.ToArray());
        command.Parameters.AddWithValue("$folderId", entry.FolderId is { } folderId ? Format(folderId) : DBNull.Value);
        command.Parameters.AddWithValue("$updatedAt", Format(entry.UpdatedAtUtc));
    }

    private static PasswordEntry Read(SqliteDataReader reader)
    {
        try
        {
            var secret = new EncryptedSecret(
                reader.GetInt32(2),
                new KeyDerivationSettings(reader.GetInt32(3), reader.GetInt32(4), reader.GetInt32(5)),
                reader.GetFieldValue<byte[]>(6),
                reader.GetFieldValue<byte[]>(7),
                reader.GetFieldValue<byte[]>(8),
                reader.GetFieldValue<byte[]>(9));

            return new PasswordEntry(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                secret,
                reader.IsDBNull(12) ? null : Guid.Parse(reader.GetString(12)),
                ParseUtc(reader.GetString(10)),
                ParseUtc(reader.GetString(11)));
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException or VaultRuleException)
        {
            throw new VaultStorageException("The vault contains a damaged entry.", exception);
        }
    }

    private static string Format(Guid id) => id.ToString("D");

    private static string Format(DateTime utc) => utc.ToString("O", CultureInfo.InvariantCulture);

    private static DateTime ParseUtc(string value) =>
        DateTime.ParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
