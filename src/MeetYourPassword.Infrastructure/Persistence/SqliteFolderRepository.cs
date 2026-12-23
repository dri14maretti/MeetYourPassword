using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;
using Microsoft.Data.Sqlite;

namespace MeetYourPassword.Infrastructure.Persistence;

public sealed class SqliteFolderRepository(VaultDatabase database) : IFolderRepository
{
    public Task<IReadOnlyList<Folder>> ListAsync(CancellationToken cancellationToken = default) =>
        database.ExecuteAsync<IReadOnlyList<Folder>>(
            async command =>
            {
                command.CommandText = "SELECT id, name FROM folders;";
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                var folders = new List<Folder>();

                while (await reader.ReadAsync(cancellationToken))
                {
                    folders.Add(Read(reader));
                }

                return folders;
            },
            cancellationToken);

    public Task AddAsync(Folder folder, CancellationToken cancellationToken = default) =>
        SaveAsync("INSERT INTO folders (id, name) VALUES ($id, $name);", folder, cancellationToken);

    public Task<bool> UpdateAsync(Folder folder, CancellationToken cancellationToken = default) =>
        SaveAsync("UPDATE folders SET name = $name WHERE id = $id;", folder, cancellationToken);

    /// <remarks>The foreign key on <c>password_entries.folder_id</c> takes the entries out of the folder.</remarks>
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        database.ExecuteAsync(
            async command =>
            {
                command.CommandText = "DELETE FROM folders WHERE id = $id;";
                command.Parameters.AddWithValue("$id", Format(id));
                return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
            },
            cancellationToken);

    private Task<bool> SaveAsync(string sql, Folder folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(folder);
        return database.ExecuteAsync(
            async command =>
            {
                command.CommandText = sql;
                command.Parameters.AddWithValue("$id", Format(folder.Id));
                command.Parameters.AddWithValue("$name", folder.Name);
                return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
            },
            cancellationToken);
    }

    private static Folder Read(SqliteDataReader reader)
    {
        try
        {
            return new Folder(Guid.Parse(reader.GetString(0)), reader.GetString(1));
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or VaultRuleException)
        {
            throw new VaultStorageException("The vault contains a damaged folder.", exception);
        }
    }

    private static string Format(Guid id) => id.ToString("D");
}
