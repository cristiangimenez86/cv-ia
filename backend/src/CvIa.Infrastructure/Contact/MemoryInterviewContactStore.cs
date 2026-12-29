using CvIa.Application.Contact;

namespace CvIa.Infrastructure.Contact;

/// <summary>Used without PostgreSQL, as in local development. A restart loses the contacts.</summary>
internal sealed class MemoryInterviewContactStore : IInterviewContactStore
{
    private sealed class Entry(InterviewContact contact)
    {
        public InterviewContact Contact { get; set; } = contact;
        public DateTimeOffset NextAttemptAt { get; set; } = contact.CreatedAt;
        public bool Sent { get; set; }
    }

    private readonly Lock _gate = new();
    private readonly List<Entry> _entries = [];

    public Task<bool> TryAddAsync(InterviewContact contact, int maxPerDay, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_entries.Count(entry => entry.Contact.CreatedAt.UtcDateTime.Date == contact.CreatedAt.UtcDateTime.Date) >= maxPerDay)
            {
                return Task.FromResult(false);
            }

            _entries.Add(new Entry(contact));
            return Task.FromResult(true);
        }
    }

    public Task<IReadOnlyList<InterviewContact>> GetDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<InterviewContact>>(
                [.. _entries.Where(entry => !entry.Sent && entry.NextAttemptAt <= now).Select(entry => entry.Contact)]);
        }
    }

    public Task MarkSentAsync(Guid id, DateTimeOffset sentAt, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            Find(id).Sent = true;
        }

        return Task.CompletedTask;
    }

    public Task PostponeAsync(Guid id, DateTimeOffset nextAttemptAt, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var entry = Find(id);
            entry.NextAttemptAt = nextAttemptAt;
            entry.Contact = entry.Contact with { Attempts = entry.Contact.Attempts + 1 };
        }

        return Task.CompletedTask;
    }

    private Entry Find(Guid id) => _entries.Single(entry => entry.Contact.Id == id);
}
