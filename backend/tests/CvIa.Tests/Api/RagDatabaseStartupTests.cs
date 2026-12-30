using CvIa.Api;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace CvIa.Tests.Api;

public sealed class RagDatabaseStartupTests
{
    [Fact]
    public async Task Retries_when_postgres_is_starting_then_connects()
    {
        var attempts = 0;
        await WebApplicationExtensions.RetryDatabaseStartupAsync(_ =>
        {
            if (++attempts < 3)
            {
                throw new PostgresException("starting", "FATAL", "FATAL", "57P03");
            }
            return Task.CompletedTask;
        }, NullLogger.Instance, CancellationToken.None, TimeSpan.Zero);

        Assert.Equal(3, attempts);
    }

    [Fact]
    public async Task Does_not_retry_invalid_credentials()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<PostgresException>(() => WebApplicationExtensions.RetryDatabaseStartupAsync(_ =>
        {
            attempts++;
            throw new PostgresException("invalid credentials", "FATAL", "FATAL", "28P01");
        }, NullLogger.Instance, CancellationToken.None, TimeSpan.Zero));

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task Stops_after_bounded_attempts()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<PostgresException>(() => WebApplicationExtensions.RetryDatabaseStartupAsync(_ =>
        {
            attempts++;
            throw new PostgresException("starting", "FATAL", "FATAL", "57P03");
        }, NullLogger.Instance, CancellationToken.None, TimeSpan.Zero));

        Assert.Equal(12, attempts);
    }

    [Fact]
    public async Task Stops_waiting_when_the_application_is_shutting_down()
    {
        using var stopping = new CancellationTokenSource();
        var attempts = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WebApplicationExtensions.RetryDatabaseStartupAsync(_ =>
        {
            attempts++;
            stopping.Cancel();
            throw new PostgresException("starting", "FATAL", "FATAL", "57P03");
        }, NullLogger.Instance, stopping.Token, TimeSpan.FromSeconds(5)));

        Assert.Equal(1, attempts);
    }
}
