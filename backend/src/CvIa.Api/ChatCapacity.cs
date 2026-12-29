using System.Threading.RateLimiting;
using CvIa.Application.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CvIa.Api;

public sealed class ChatCapacity(
    IOptions<ChatRateLimitingOptions> options,
    IOptions<RagOptions> ragOptions,
    NpgsqlDataSource? database = null) : IDisposable
{
    private readonly ConcurrencyLimiter _concurrency = new(new ConcurrencyLimiterOptions
    {
        PermitLimit = Math.Max(1, options.Value.MaxConcurrentRequests),
        QueueLimit = 0
    });

    private readonly FixedWindowRateLimiter _daily = new(new FixedWindowRateLimiterOptions
    {
        PermitLimit = Math.Max(1, options.Value.MaxRequestsPerDay),
        Window = TimeSpan.FromDays(1),
        AutoReplenishment = true,
        QueueLimit = 0
    });

    internal RateLimitLease AcquireConcurrency() => _concurrency.AttemptAcquire();
    internal async ValueTask<TimeSpan?> AcquireDailyRequestAsync(CancellationToken cancellationToken)
    {
        if (database is null || !ragOptions.Value.Enabled)
        {
            using var lease = _daily.AttemptAcquire();
            return lease.IsAcquired ? null :
                lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : TimeSpan.FromDays(1);
        }

        var now = DateTime.UtcNow;
        var day = DateOnly.FromDateTime(now);
        // A single upsert enforces the quota across API processes and restarts.
        await using var command = database.CreateCommand("""
            INSERT INTO chat_daily_quota (id, utc_day, requests) VALUES (1, $1, 1)
            ON CONFLICT (id) DO UPDATE
            SET utc_day = EXCLUDED.utc_day,
                requests = CASE WHEN chat_daily_quota.utc_day = EXCLUDED.utc_day
                                THEN chat_daily_quota.requests + 1 ELSE 1 END
            WHERE chat_daily_quota.utc_day < EXCLUDED.utc_day
               OR (chat_daily_quota.utc_day = EXCLUDED.utc_day AND chat_daily_quota.requests < $2)
            """);
        command.Parameters.Add(new NpgsqlParameter<DateOnly> { TypedValue = day });
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = Math.Max(1, options.Value.MaxRequestsPerDay) });
        var updated = await command.ExecuteNonQueryAsync(cancellationToken);
        return updated == 1 ? null : now.Date.AddDays(1) - now;
    }

    public void Dispose()
    {
        _concurrency.Dispose();
        _daily.Dispose();
    }
}
