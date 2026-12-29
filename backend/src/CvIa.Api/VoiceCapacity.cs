using CvIa.Application.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CvIa.Api;

/// <summary>
/// Caps voice time per UTC day, for each visitor and for all of them. A call reserves its full length and returns
/// what it did not use. Visitor totals stay in memory so that no address is stored; a restart clears them, but not
/// the shared total kept in the database.
/// </summary>
public sealed class VoiceCapacity(
    IOptions<VoiceChatOptions> options,
    IOptions<RagOptions> ragOptions,
    TimeProvider timeProvider,
    NpgsqlDataSource? database = null) : IDisposable
{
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

    /// <summary>Returns no reservation when the remaining time cannot cover a full call.</summary>
    internal async Task<(Reservation? Reservation, Limit Reached)> TryReserveAsync(
        int seconds, string visitor, CancellationToken cancellationToken)
    {
        var reservation = new Reservation(DateOnly.FromDateTime(UtcNow), seconds, visitor);
        if (!TryReserveForVisitor(reservation))
        {
            return (null, Limit.Visitor);
        }

        var reserved = false;
        try
        {
            reserved = await TryReserveForEveryoneAsync(reservation.Day, seconds, cancellationToken);
            return reserved ? (reservation, Limit.None) : (null, Limit.Everyone);
        }
        finally
        {
            if (!reserved)
            {
                CorrectVisitor(reservation, -seconds);
            }
        }
    }

    private bool TryReserveForVisitor(Reservation reservation)
    {
        lock (_gate)
        {
            if (_visitorDay != reservation.Day)
            {
                _visitorDay = reservation.Day;
                _visitorSeconds.Clear();
            }

            var total = _visitorSeconds.GetValueOrDefault(reservation.Visitor) + reservation.Seconds;
            if (total > options.Value.MaxSecondsPerVisitorPerDay)
            {
                return false;
            }

            _visitorSeconds[reservation.Visitor] = total;
            return true;
        }
    }

    private void CorrectVisitor(Reservation reservation, int correction)
    {
        lock (_gate)
        {
            if (_visitorDay != reservation.Day)
            {
                return;
            }

            var total = _visitorSeconds.GetValueOrDefault(reservation.Visitor) + correction;
            if (total > 0)
            {
                _visitorSeconds[reservation.Visitor] = total;
            }
            else
            {
                _visitorSeconds.Remove(reservation.Visitor);
            }
        }
    }

    private async Task<bool> TryReserveForEveryoneAsync(DateOnly day, int seconds, CancellationToken cancellationToken)
    {
        var limit = options.Value.MaxSecondsPerDay;
        if (seconds > limit)
        {
            return false;
        }

        if (!UsesDatabase)
        {
            lock (_gate)
            {
                var used = _day == day ? _usedSeconds : 0;
                if (used + seconds > limit)
                {
                    return false;
                }

                (_day, _usedSeconds) = (day, used + seconds);
                return true;
            }
        }

        // A single upsert enforces the allowance across API processes and restarts.
        await using var command = database!.CreateCommand("""
            INSERT INTO voice_daily_quota (id, utc_day, seconds) VALUES (1, $1, $2)
            ON CONFLICT (id) DO UPDATE
            SET utc_day = EXCLUDED.utc_day,
                seconds = CASE WHEN voice_daily_quota.utc_day = EXCLUDED.utc_day
                               THEN voice_daily_quota.seconds + EXCLUDED.seconds ELSE EXCLUDED.seconds END
            WHERE voice_daily_quota.utc_day < EXCLUDED.utc_day
               OR (voice_daily_quota.utc_day = EXCLUDED.utc_day AND voice_daily_quota.seconds + EXCLUDED.seconds <= $3)
            """);
        command.Parameters.Add(new NpgsqlParameter<DateOnly> { TypedValue = day });
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = seconds });
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = limit });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    /// <summary>Corrects the reservation to the time used, unless a new day has already reset the counter.</summary>
    internal async Task SettleAsync(Reservation reservation, int usedSeconds)
    {
        var correction = usedSeconds - reservation.Seconds;
        CorrectVisitor(reservation, correction);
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
