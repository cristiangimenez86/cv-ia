using CvIa.Application.Contact;
using Npgsql;

namespace CvIa.Infrastructure.Contact;

internal sealed class PostgresInterviewContactStore(NpgsqlDataSource database) : IInterviewContactStore
{
    private const int BatchSize = 20;

    public async Task<bool> TryAddAsync(InterviewContact contact, int maxPerDay, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            INSERT INTO interview_contacts
                (id, created_at, lang, name, email, company, role, message, conversation, next_attempt_at)
            SELECT $1, $2, $3, $4, $5, $6, $7, $8, $9, $2
            WHERE (SELECT count(*) FROM interview_contacts WHERE created_at >= $10) < $11
            """);
        var createdAt = contact.CreatedAt.UtcDateTime;
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = contact.Id });
        command.Parameters.Add(new NpgsqlParameter<DateTime> { TypedValue = createdAt });
        foreach (var text in new[]
                 {
                     contact.Lang, contact.Name, contact.Email, contact.Company, contact.Role, contact.Message, contact.Conversation
                 })
        {
            command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = text });
        }

        command.Parameters.Add(new NpgsqlParameter<DateTime> { TypedValue = createdAt.Date });
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = maxPerDay });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<IReadOnlyList<InterviewContact>> GetDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            SELECT id, created_at, lang, name, email, company, role, message, conversation, attempts
            FROM interview_contacts
            WHERE emailed_at IS NULL AND next_attempt_at <= $1
            ORDER BY created_at
            LIMIT $2
            """);
        command.Parameters.Add(new NpgsqlParameter<DateTime> { TypedValue = now.UtcDateTime });
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = BatchSize });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var contacts = new List<InterviewContact>();
        while (await reader.ReadAsync(cancellationToken))
        {
            contacts.Add(new InterviewContact(
                reader.GetGuid(0), reader.GetFieldValue<DateTimeOffset>(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8),
                reader.GetInt32(9)));
        }

        return contacts;
    }

    public Task MarkSentAsync(Guid id, DateTimeOffset sentAt, CancellationToken cancellationToken) =>
        UpdateAsync("UPDATE interview_contacts SET emailed_at = $2 WHERE id = $1", id, sentAt, cancellationToken);

    public Task PostponeAsync(Guid id, DateTimeOffset nextAttemptAt, CancellationToken cancellationToken) =>
        UpdateAsync("UPDATE interview_contacts SET next_attempt_at = $2, attempts = attempts + 1 WHERE id = $1",
            id, nextAttemptAt, cancellationToken);

    private async Task UpdateAsync(string sql, Guid id, DateTimeOffset time, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = id });
        command.Parameters.Add(new NpgsqlParameter<DateTime> { TypedValue = time.UtcDateTime });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
