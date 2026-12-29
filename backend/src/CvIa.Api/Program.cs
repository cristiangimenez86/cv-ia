using CvIa.Api;
using CvIa.Api.Middleware;
using CvIa.Application.Configuration;
using CvIa.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 128 * 1024);
builder.Services.AddRequestTimeouts(options =>
{
    options.AddPolicy("Chat", TimeSpan.FromSeconds(75));
    options.AddPolicy("RagIngestion", TimeSpan.FromMinutes(5));
});

builder.Services.Configure<SiteCorsOptions>(builder.Configuration.GetSection(SiteCorsOptions.SectionName));
builder.Services.AddOptions<ApiAccessOptions>()
    .BindConfiguration(ApiAccessOptions.SectionName)
    .Validate(options => !options.RequireToken || !string.IsNullOrWhiteSpace(options.Token),
        "ApiAccess:Token is required when ApiAccess:RequireToken is enabled.")
    .ValidateOnStart();
builder.Services.Configure<ChatRateLimitingOptions>(builder.Configuration.GetSection(ChatRateLimitingOptions.SectionName));

builder.Services.AddControllers();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<RagIngestionSingleFlightGate>();

builder.Services.AddConfiguredForwardedHeaders(builder.Configuration);
builder.Services.AddChatRateLimiting();
builder.Services.AddSingleton<ChatCapacity>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<VoiceCapacity>();
builder.Services.AddSingleton<InterviewContactLimiter>();
builder.Services.AddSiteCors(builder.Configuration, ApiConstants.CorsPolicyName);

var app = builder.Build();

await app.ApplyRagMigrationsIfConfiguredAsync();

DevelopmentMode.LogOpenAiDevelopmentSummary(app.Environment, builder.Configuration, app.Logger);

app.UseForwardedHeadersIfEnabled();
app.UseCors(ApiConstants.CorsPolicyName);
app.UseMiddleware<ApiAccessBearerMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseRequestTimeouts();
app.UseRateLimiter();
app.MapControllers();

app.Run();

/// <summary>Marker so <c>WebApplicationFactory&lt;Program&gt;</c> can locate the entry assembly from the test project.</summary>
public partial class Program;
