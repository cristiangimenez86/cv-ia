namespace CvIa.Application.Contact;

/// <summary>Keeps contacts and tracks which ones still have to be emailed. Nothing deletes them.</summary>
public interface IInterviewContactStore
{
    /// <summary>Returns false when <paramref name="maxPerDay"/> contacts were already stored that UTC day.</summary>
    Task<bool> TryAddAsync(InterviewContact contact, int maxPerDay, CancellationToken cancellationToken);

    Task<IReadOnlyList<InterviewContact>> GetDueAsync(DateTimeOffset now, CancellationToken cancellationToken);
    Task MarkSentAsync(Guid id, DateTimeOffset sentAt, CancellationToken cancellationToken);
    Task PostponeAsync(Guid id, DateTimeOffset nextAttemptAt, CancellationToken cancellationToken);
}
