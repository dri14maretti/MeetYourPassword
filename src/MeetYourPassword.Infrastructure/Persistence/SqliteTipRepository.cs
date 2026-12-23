using MeetYourPassword.Application.Abstractions;
using MeetYourPassword.Application.Exceptions;
using MeetYourPassword.Domain;
using Microsoft.Data.Sqlite;

namespace MeetYourPassword.Infrastructure.Persistence;

public sealed class SqliteTipRepository(VaultDatabase database) : ITipRepository
{
    public Task<IReadOnlyList<Tip>> ListAsync(CancellationToken cancellationToken = default) =>
        database.ExecuteAsync<IReadOnlyList<Tip>>(
            async command =>
            {
                command.CommandText = "SELECT id, description, text FROM tips;";
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                var tips = new List<Tip>();

                while (await reader.ReadAsync(cancellationToken))
                {
                    tips.Add(Read(reader));
                }

                return tips;
            },
            cancellationToken);

    public Task<Tip?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        database.ExecuteAsync(
            async command =>
            {
                command.CommandText = "SELECT id, description, text FROM tips WHERE id = $id;";
                command.Parameters.AddWithValue("$id", Format(id));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
            },
            cancellationToken);

    public Task AddAsync(Tip tip, CancellationToken cancellationToken = default) =>
        SaveAsync("INSERT INTO tips (id, description, text) VALUES ($id, $description, $text);", tip, cancellationToken);

    public Task<bool> UpdateAsync(Tip tip, CancellationToken cancellationToken = default) =>
        SaveAsync("UPDATE tips SET description = $description, text = $text WHERE id = $id;", tip, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        database.ExecuteAsync(
            async command =>
            {
                command.CommandText = "DELETE FROM tips WHERE id = $id;";
                command.Parameters.AddWithValue("$id", Format(id));
                return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
            },
            cancellationToken);

    private Task<bool> SaveAsync(string sql, Tip tip, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tip);
        return database.ExecuteAsync(
            async command =>
            {
                command.CommandText = sql;
                command.Parameters.AddWithValue("$id", Format(tip.Id));
                command.Parameters.AddWithValue("$description", tip.Description);
                command.Parameters.AddWithValue("$text", tip.Text);
                return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
            },
            cancellationToken);
    }

    private static Tip Read(SqliteDataReader reader)
    {
        try
        {
            return new Tip(Guid.Parse(reader.GetString(0)), reader.GetString(1), reader.GetString(2));
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or VaultRuleException)
        {
            throw new VaultStorageException("The vault contains a damaged tip.", exception);
        }
    }

    private static string Format(Guid id) => id.ToString("D");
}
