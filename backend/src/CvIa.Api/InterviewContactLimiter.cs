using CvIa.Application.Configuration;
using Microsoft.Extensions.Options;

namespace CvIa.Api;

/// <summary>Caps contacts per visitor and UTC day. Kept in memory so that no address is stored.</summary>
public sealed class InterviewContactLimiter(IOptions<InterviewContactOptions> options, TimeProvider timeProvider)
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, int> _visitors = new(StringComparer.Ordinal);
    private DateOnly _day;

    internal bool TryAcquire(string visitor)
    {
        lock (_gate)
        {
            var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
            if (_day != today)
            {
                _day = today;
                _visitors.Clear();
            }

            var count = _visitors.GetValueOrDefault(visitor);
            if (count >= options.Value.MaxPerVisitorPerDay)
            {
                return false;
            }

            _visitors[visitor] = count + 1;
            return true;
        }
    }

    /// <summary>Returns an attempt that was not stored, so that a server failure does not count against the visitor.</summary>
    internal void Release(string visitor)
    {
        lock (_gate)
        {
            if (_visitors.TryGetValue(visitor, out var count) && count > 0)
            {
                _visitors[visitor] = count - 1;
            }
        }
    }
}
