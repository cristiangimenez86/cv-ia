using CvIa.Application.Configuration;
using CvIa.Application.Contact;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Contact;

/// <summary>Emails stored contacts and keeps retrying the ones that fail.</summary>
internal sealed class InterviewContactDeliveryService(
    IInterviewContactStore store,
    IInterviewContactMailer mailer,
    IOptions<InterviewContactOptions> options,
    TimeProvider timeProvider,
    ILogger<InterviewContactDeliveryService> logger) : BackgroundService, IInterviewContactDelivery
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaxDelay = TimeSpan.FromHours(6);
    private readonly SemaphoreSlim _wake = new(0);

    public void Wake() => _wake.Release();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsAvailable)
        {
            logger.LogInformation("Interview contact form is off: mail delivery is not configured.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeliverDueAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not read or update interview contacts.");
            }

            await _wake.WaitAsync(CheckInterval, stoppingToken);
        }
    }

    internal async Task DeliverDueAsync(CancellationToken cancellationToken)
    {
        foreach (var contact in await store.GetDueAsync(timeProvider.GetUtcNow(), cancellationToken))
        {
            try
            {
                await mailer.SendAsync(contact, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                var delay = RetryDelay(contact.Attempts);
                // A mail server's error text can repeat the addresses, so log only its type.
                logger.LogWarning("Interview contact email failed. ContactId={ContactId} Error={Error} RetryIn={Delay}",
                    contact.Id, ex.GetType().Name, delay);
                await store.PostponeAsync(contact.Id, timeProvider.GetUtcNow() + delay, cancellationToken);
                continue;
            }

            await store.MarkSentAsync(contact.Id, timeProvider.GetUtcNow(), cancellationToken);
            logger.LogInformation("Interview contact email sent. ContactId={ContactId}", contact.Id);
        }
    }

    /// <summary>1, 2, 4... minutes, up to six hours.</summary>
    internal static TimeSpan RetryDelay(int attempts)
    {
        var delay = TimeSpan.FromMinutes(Math.Pow(2, Math.Min(attempts, 10)));
        return delay < MaxDelay ? delay : MaxDelay;
    }

    public override void Dispose()
    {
        _wake.Dispose();
        base.Dispose();
    }
}
