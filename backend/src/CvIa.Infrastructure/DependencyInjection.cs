using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Contact;
using CvIa.Application.Rag;
using CvIa.Application.Voice;
using CvIa.Infrastructure.Contact;
using CvIa.Infrastructure.OpenAi;
using CvIa.Infrastructure.Rag.Configuration;
using CvIa.Infrastructure.Rag.Persistence;
using CvIa.Infrastructure.Rag.Persistence.Repositories;
using CvIa.Infrastructure.Rag.Services;
using CvIa.Infrastructure.Rag.SourceLoaders;
using CvIa.Infrastructure.Services;
using CvIa.Infrastructure.Voice;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace CvIa.Infrastructure;

public static class DependencyInjection
{
    private static readonly TimeSpan HttpClientHandlerLifetime = TimeSpan.FromMinutes(5);

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        BindOptions(services, configuration);
        AddCvServices(services);
        AddRagInfrastructure(services, configuration);
        AddOpenAiChatInfrastructure(services, configuration);
        AddVoiceInfrastructure(services);
        AddInterviewContactInfrastructure(services);
        return services;
    }

    private static void BindOptions(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenAiChatOptions>(configuration.GetSection(OpenAiChatOptions.SectionName));
        services.Configure<CvApiOptions>(configuration.GetSection(CvApiOptions.SectionName));
        services.Configure<VoiceChatOptions>(configuration.GetSection(VoiceChatOptions.SectionName));
        services.Configure<InterviewContactOptions>(configuration.GetSection(InterviewContactOptions.SectionName));
        services.Configure<RagOptions>(configuration.GetSection(RagOptions.SectionName));
    }

    private static void AddCvServices(IServiceCollection services)
    {
        services.AddScoped<ICvQueryService, CvPdfAssetService>();
        services.AddSingleton<CvMarkdownContentStore>();
        services.AddHostedService<CvMarkdownContentStartupLoader>();
    }

    private static void AddRagInfrastructure(IServiceCollection services, IConfiguration configuration)
    {
        var ragConnectionString = configuration.GetConnectionString("Rag");
        if (string.IsNullOrWhiteSpace(ragConnectionString))
        {
            services.AddScoped<IRagIngestionService, DisabledRagIngestionService>();
            services.AddScoped<IRagRetrievalService, DisabledRagRetrievalService>();
            services.AddScoped<IRagSourceLoaderRegistry, DisabledRagSourceLoaderRegistry>();
            services.AddScoped<IChatRagContextBuilder, DisabledChatRagContextBuilder>();
            return;
        }

        services.AddSingleton(_ =>
        {
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(ragConnectionString);
            dataSourceBuilder.UseVector();
            return dataSourceBuilder.Build();
        });

        services.AddDbContext<RagDbContext>((sp, options) =>
        {
            var dataSource = sp.GetRequiredService<NpgsqlDataSource>();
            // Migrations live in CvIa.Api (EF Core 10: MigrationsAssembly on relational builder, not UseMigrationsAssembly).
            options.UseNpgsql(dataSource, npgsql =>
            {
                npgsql.UseVector();
                npgsql.MigrationsAssembly("CvIa.Api");
            });
        });

        services.AddScoped<IRagSourceLoader, CvSectionsRagSourceLoader>();
        services.AddScoped<IRagSourceLoaderRegistry, RagSourceLoaderRegistry>();
        services.AddScoped<RagChunkSimilarityRepository>();
        services.AddScoped<IRagIngestionService, RagIngestionService>();
        services.AddScoped<IRagRetrievalService, RagRetrievalService>();
        services.AddHostedService<RagConfigurationStartupValidator>();

        services
            .AddHttpClient<OpenAiEmbeddingsClient>(ConfigureOpenAiHttpClient)
            .SetHandlerLifetime(HttpClientHandlerLifetime);

        services.AddScoped<IOpenAiEmbeddingsClient>(sp => sp.GetRequiredService<OpenAiEmbeddingsClient>());
        services.AddScoped<IChatRagContextBuilder, RagChatContextBuilder>();
    }

    private static void AddOpenAiChatInfrastructure(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IOpenAiChatPromptBuilder, OpenAiChatPromptBuilder>();
        services.AddHostedService<OpenAiChatConfigurationStartupValidator>();
        services.AddSingleton<IOpenAiHttpRequestHeadersApplier, OpenAiHttpRequestHeadersApplier>();
        services.AddSingleton<IOpenAiChatHttpResponseProcessor, OpenAiChatHttpResponseProcessor>();
        services.AddSingleton<IChatOutputPolicy, AllowlistChatOutputPolicy>();

        var snapshot = configuration.GetSection(OpenAiChatOptions.SectionName).Get<OpenAiChatOptions>() ?? new OpenAiChatOptions();
        var useStub = snapshot.UseStubChatService || string.IsNullOrWhiteSpace(snapshot.ApiKey);

        if (useStub)
        {
            services.AddScoped<IChatCompletionService, StubChatCompletionService>();
            return;
        }

        services
            .AddHttpClient<OpenAiChatCompletionService>(ConfigureOpenAiHttpClient)
            .SetHandlerLifetime(HttpClientHandlerLifetime);

        services.AddScoped<IChatCompletionService>(sp => sp.GetRequiredService<OpenAiChatCompletionService>());
    }

    private static void AddVoiceInfrastructure(IServiceCollection services)
    {
        services.AddHttpClient(LiveVoiceCallService.HttpClientName).SetHandlerLifetime(HttpClientHandlerLifetime);
        services.AddSingleton<VoicePromptBuilder>();
        services.AddSingleton<LiveVoiceCallService>();
        services.AddSingleton<IVoiceCallService>(sp => sp.GetRequiredService<LiveVoiceCallService>());
        services.AddHostedService(sp => sp.GetRequiredService<LiveVoiceCallService>());
    }

    private static void AddInterviewContactInfrastructure(IServiceCollection services)
    {
        // The table exists only when migrations run, which depends on RAG being enabled.
        services.AddSingleton<IInterviewContactStore>(sp =>
            sp.GetService<NpgsqlDataSource>() is { } database && sp.GetRequiredService<IOptions<RagOptions>>().Value.Enabled
                ? new PostgresInterviewContactStore(database)
                : new MemoryInterviewContactStore());
        services.AddSingleton<IInterviewContactMailer, InterviewContactMailer>();
        services.AddSingleton<InterviewContactDeliveryService>();
        services.AddSingleton<IInterviewContactDelivery>(sp => sp.GetRequiredService<InterviewContactDeliveryService>());
        services.AddHostedService(sp => sp.GetRequiredService<InterviewContactDeliveryService>());
    }

    /// <summary>
    /// Sets <c>BaseAddress</c> and <c>Timeout</c> for OpenAI HTTP clients. Authorization and OpenAI-* headers
    /// are intentionally set per-request (DefaultRequestHeaders are unreliable for some OpenAI key types).
    /// </summary>
    private static void ConfigureOpenAiHttpClient(IServiceProvider sp, HttpClient client)
    {
        var options = sp.GetRequiredService<IOptions<OpenAiChatOptions>>().Value;
        client.BaseAddress = OpenAiBaseUrl.ResolveBaseAddress(options.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.HttpTimeoutSeconds));
    }
}
