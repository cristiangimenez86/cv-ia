using CvIa.Application.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CvIa.Api;

/// <summary>
/// Caps voice time per UTC day, for each visitor and for all of them. A call reserves the time it may last and
/// returns what it did not use. Visitor totals stay in memory so that no address is stored; a restart clears them, but not
/// the shared total kept in the database.
/// </summary>
public sealed class VoiceCapacity(
    IOptions<VoiceChatOptions> options,
    IOptions<RagOptions> ragOptions,
    TimeProvider timeProvider,
    NpgsqlDataSource? database = null) : IDisposable
{
    /// <summary>Leaves room for a short exchange and the goodbye.</summary>
    internal const int MinimumCallSeconds = 60;

    private readonly SemaphoreSlim _calls = new(Math.Max(1, options.Value.MaxConcurrentCalls));
    private readonly Lock _gate = new();
    private readonly Dictionary<string, int> _visitorSeconds = new(StringComparer.Ordinal);
    private DateOnly _visitorDay;
    private DateOnly _day;
    private int _usedSeconds;

    internal sealed record Reservation(DateOnly Day, int Seconds, string Visitor);

    internal enum Limit { None, Visitor, Everyone }

    private bool UsesDatabase => database is not null && ragOptions.Value.Enabled;
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    internal bool TryEnterCall() => _calls.Wait(0);
    internal void LeaveCall() => _calls.Release();
    internal TimeSpan UntilNextDay() => UtcNow.Date.AddDays(1) - UtcNow;

    /// <summary>
    /// Reserves the requested time, or what is left of it. Returns no reservation when what is left is too short for
    /// a conversation.
    /// </summary>
    internal async Task<(Reservation? Reservation, Limit Reached)> TryReserveAsync(
        int seconds, string visitor, CancellationToken cancellationToken)
    {
        var day = DateOnly.FromDateTime(UtcNow);
        var minimum = Math.Min(seconds, MinimumCallSeconds);
        var forVisitor = ReserveForVisitor(day, seconds, minimum, visitor);
        if (forVisitor == 0)
        {
            return (null, Limit.Visitor);
        }

        var granted = 0;
        try
        {
            granted = await ReserveForEveryoneAsync(day, forVisitor, minimum, cancellationToken);
            return granted > 0 ? (new Reservation(day, granted, visitor), Limit.None) : (null, Limit.Everyone);
        }
        finally
        {
            CorrectVisitor(day, visitor, granted - forVisitor);
        }
    }

    /// <summary>The time to grant, or zero when less than the minimum is left.</summary>
    private static int Grant(int limit, int used, int seconds, int minimum)
    {
        var granted = Math.Min(seconds, limit - used);
        return granted >= minimum ? granted : 0;
    }

    private int ReserveForVisitor(DateOnly day, int seconds, int minimum, string visitor)
    {
        lock (_gate)
        {
            if (_visitorDay != day)
            {
                _visitorDay = day;
                _visitorSeconds.Clear();
            }

            var used = _visitorSeconds.GetValueOrDefault(visitor);
            var granted = Grant(options.Value.MaxSecondsPerVisitorPerDay, used, seconds, minimum);
            if (granted > 0)
            {
                _visitorSeconds[visitor] = used + granted;
            }

            return granted;
        }
    }

    private void CorrectVisitor(DateOnly day, string visitor, int correction)
    {
        lock (_gate)
        {
            if (_visitorDay != day)
            {
                return;
            }

            var total = _visitorSeconds.GetValueOrDefault(visitor) + correction;
            if (total > 0)
            {
                _visitorSeconds[visitor] = total;
            }
            else
            {
                _visitorSeconds.Remove(visitor);
            }
        }
    }

    private async Task<int> ReserveForEveryoneAsync(DateOnly day, int seconds, int minimum, CancellationToken cancellationToken)
    {
        var limit = options.Value.MaxSecondsPerDay;
        if (!UsesDatabase)
        {
            lock (_gate)
            {
                var used = _day == day ? _usedSeconds : 0;
                var granted = Grant(limit, used, seconds, minimum);
                if (granted > 0)
                {
                    (_day, _usedSeconds) = (day, used + granted);
                }

                return granted;
            }
        }

        // The row lock enforces the allowance across API processes and restarts.
        await using var connection = await database!.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var create = new NpgsqlCommand(
            "INSERT INTO voice_daily_quota (id, utc_day, seconds) VALUES (1, $1, 0) ON CONFLICT (id) DO NOTHING", connection, transaction))
        {
            create.Parameters.Add(new NpgsqlParameter<DateOnly> { TypedValue = day });
            await create.ExecuteNonQueryAsync(cancellationToken);
        }

        DateOnly storedDay;
        int stored;
        await using (var read = new NpgsqlCommand(
            "SELECT utc_day, seconds FROM voice_daily_quota WHERE id = 1 FOR UPDATE", connection, transaction))
        await using (var row = await read.ExecuteReaderAsync(cancellationToken))
        {
            await row.ReadAsync(cancellationToken);
            (storedDay, stored) = (row.GetFieldValue<DateOnly>(0), row.GetInt32(1));
        }

        var reserved = storedDay > day ? 0 : Grant(limit, storedDay == day ? stored : 0, seconds, minimum);
        if (reserved > 0)
        {
            await using var update = new NpgsqlCommand(
                "UPDATE voice_daily_quota SET utc_day = $1, seconds = $2 WHERE id = 1", connection, transaction);
            update.Parameters.Add(new NpgsqlParameter<DateOnly> { TypedValue = day });
            update.Parameters.Add(new NpgsqlParameter<int> { TypedValue = (storedDay == day ? stored : 0) + reserved });
            await update.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return reserved;
    }

    /// <summary>Corrects the reservation to the time used, unless a new day has already reset the counter.</summary>
    internal async Task SettleAsync(Reservation reservation, int usedSeconds)
    {
        var correction = usedSeconds - reservation.Seconds;
        CorrectVisitor(reservation.Day, reservation.Visitor, correction);
        if (!UsesDatabase)
        {
            lock (_gate)
            {
                if (_day == reservation.Day)
                {
                    _usedSeconds = Math.Max(0, _usedSeconds + correction);
                }
            }

            return;
        }

        await using var command = database!.CreateCommand(
            "UPDATE voice_daily_quota SET seconds = GREATEST(0, seconds + $1) WHERE id = 1 AND utc_day = $2");
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = correction });
        command.Parameters.Add(new NpgsqlParameter<DateOnly> { TypedValue = reservation.Day });
        await command.ExecuteNonQueryAsync();
    }

    public void Dispose() => _calls.Dispose();
}
