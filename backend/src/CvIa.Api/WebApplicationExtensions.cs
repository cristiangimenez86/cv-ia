using CvIa.Application.Configuration;
using CvIa.Infrastructure.Rag.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CvIa.Api;

internal static class WebApplicationExtensions
{
    /// <summary>Applies pending EF Core migrations for the RAG database when RAG is enabled and a DbContext is registered.</summary>
    internal static async Task ApplyRagMigrationsIfConfiguredAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var ragOptions = scope.ServiceProvider.GetRequiredService<IOptions<RagOptions>>().Value;
        if (!ragOptions.Enabled)
        {
            return;
        }

        var db = scope.ServiceProvider.GetService<RagDbContext>();
        if (db is null)
        {
            return;
        }

        var stopping = app.Lifetime.ApplicationStopping;
        await RetryDatabaseStartupAsync(
            ct => db.Database.OpenConnectionAsync(ct), app.Logger, stopping, TimeSpan.FromSeconds(5));
        try
        {
            await db.Database.MigrateAsync(stopping);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
        app.Logger.LogInformation("RAG database schema is up to date (EF migrations applied).");
    }

    internal static async Task RetryDatabaseStartupAsync(
        Func<CancellationToken, Task> connect, ILogger logger, CancellationToken cancellationToken, TimeSpan retryDelay)
    {
        const int maxAttempts = 12;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await connect(cancellationToken);
                return;
            }
            catch (NpgsqlException ex) when (attempt < maxAttempts &&
                (ex.IsTransient || ex is PostgresException { SqlState: "57P03" }))
            {
                logger.LogWarning("RAG database is temporarily unavailable during startup. Retrying ({Attempt}/{MaxAttempts}).", attempt, maxAttempts);
                await Task.Delay(retryDelay, cancellationToken);
            }
        }
    }

    /// <summary>Activates <see cref="Microsoft.AspNetCore.Builder.ForwardedHeadersExtensions.UseForwardedHeaders"/> when configured (default true).</summary>
    internal static IApplicationBuilder UseForwardedHeadersIfEnabled(this WebApplication app)
    {
        if (app.Configuration.GetValue("ForwardedHeaders:Enabled", true))
        {
            app.UseForwardedHeaders();
        }

        return app;
    }
}
