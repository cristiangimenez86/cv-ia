using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Contracts;
using CvIa.Application.Exceptions;
using CvIa.Application.Rag;
using CvIa.Infrastructure.OpenAi;
using CvIa.Infrastructure.OpenAi.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;

namespace CvIa.Infrastructure.Services;

/// <summary>
/// Checks the question's scope while retrieving CV references, then generates an answer from the accepted question.
/// Both provider stages use the 429 retry policy. Answers pass through <see cref="IChatOutputPolicy"/>.
/// </summary>
public sealed class OpenAiChatCompletionService : IChatCompletionService
{
    private const int MaxScopeTokens = 1024;
    private const string ContactMarker = "CONTACT ";
    private readonly HttpClient _httpClient;
    private readonly OpenAiChatOptions _options;
    private readonly IOpenAiChatPromptBuilder _promptBuilder;
    private readonly IOpenAiHttpRequestHeadersApplier _headersApplier;
    private readonly IOpenAiChatHttpResponseProcessor _responseProcessor;
    private readonly IChatRagContextBuilder _ragContextBuilder;
    private readonly IChatOutputPolicy _outputPolicy;
    private readonly ILogger<OpenAiChatCompletionService> _logger;
    private readonly ResiliencePipeline<HttpResponseMessage> _openAi429RetryPipeline;

    public OpenAiChatCompletionService(
        HttpClient httpClient,
        IOptions<OpenAiChatOptions> options,
        IOpenAiChatPromptBuilder promptBuilder,
        IOpenAiHttpRequestHeadersApplier headersApplier,
        IOpenAiChatHttpResponseProcessor responseProcessor,
        IChatRagContextBuilder ragContextBuilder,
        IChatOutputPolicy outputPolicy,
        ILogger<OpenAiChatCompletionService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _promptBuilder = promptBuilder;
        _headersApplier = headersApplier;
        _responseProcessor = responseProcessor;
        _ragContextBuilder = ragContextBuilder;
        _outputPolicy = outputPolicy;
        _logger = logger;
        _openAi429RetryPipeline = OpenAiChatHttpRetryPipeline.Create429RetryPipeline(logger);
    }

    public async Task<ChatResponseDto> CompleteAsync(ChatRequestDto request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var correlationId = Guid.NewGuid().ToString("N");

        var normalizedLang = SupportedLanguages.NormalizeOrDefault(request.Lang);
        var latest = request.Messages.LastOrDefault();
        var scopeMessages = _promptBuilder.BuildScopeMessages(request.Messages, normalizedLang);
        if (scopeMessages.Count == 0 || latest is null || !string.Equals(latest.Role, "user", StringComparison.OrdinalIgnoreCase))
        {
            throw new OpenAiChatException(
                StatusCodes.Status400BadRequest,
                new ErrorResponse("invalid_request", "Provide a conversation ending with a user message."));
        }

        var latestContent = ChatInputNormalizer.NormalizeAndTruncate(latest.Content, Math.Max(200, _options.MaxMessageChars));

        // Retrieve while the scope check runs. The result is used only if the question is accepted unchanged;
        // text that the scope check declines or trims never reaches the answer.
        using var earlyRetrievalCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var earlyRetrieval = _ragContextBuilder.BuildAsync(
            WithLatestQuestion(request, latest, latestContent), normalizedLang, earlyRetrievalCancellation.Token);
        try
        {
            var decision = await RequestCompletionAsync(
                BuildOpenAiRequest(scopeMessages, maxTokens: MaxScopeTokens, temperature: 0), correlationId, stopwatch, cancellationToken);
            // Only shows a form. The rest of the decision goes through the same checks as any other.
            var suggestsContact = decision.Message.Content.StartsWith(ContactMarker, StringComparison.Ordinal);
            if (suggestsContact)
            {
                decision = decision with
                {
                    Message = decision.Message with { Content = decision.Message.Content[ContactMarker.Length..].TrimStart() }
                };
            }

            var selectedQuestion = SelectProfessionalQuestion(decision.Message.Content, latestContent);
            if (selectedQuestion is null && decision.Message.Content is ("RESUME" or "OFF_TOPIC") &&
                request.Messages.Count > 1 && ChatOfferReply.IsMatch(latestContent))
            {
                selectedQuestion = latestContent;
            }
            if (selectedQuestion is null && decision.Message.Content is ("RESUME" or "OFF_TOPIC") &&
                _promptBuilder.IsStandaloneInterviewMessage(latestContent, normalizedLang))
            {
                selectedQuestion = latestContent;
            }

            if (selectedQuestion is null)
            {
                return decision with
                {
                    Message = ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage(
                        normalizedLang,
                        resumeInterview: decision.Message.Content == "RESUME",
                        previousReply: request.Messages.Count >= 2 ? request.Messages[^2].Content : null),
                    Citations = null
                };
            }

            var filteredRequest = WithLatestQuestion(request, latest, selectedQuestion);
            ChatRagContext ragContext;
            if (IsSameQuestion(selectedQuestion, latestContent))
            {
                ragContext = await earlyRetrieval;
            }
            else
            {
                // The scoped DbContext cannot run two queries at once, so finish the early one first.
                await DiscardAsync(earlyRetrieval, earlyRetrievalCancellation);
                ragContext = await _ragContextBuilder.BuildAsync(filteredRequest, normalizedLang, cancellationToken);
            }

            var payloads = _promptBuilder.BuildMessages(filteredRequest.Messages, filteredRequest.Lang, ragContext.Markdown);
            if (suggestsContact)
            {
                payloads = [payloads[0] with { Content = $"{payloads[0].Content}\n\n{ChatPersonaRules.ContactFormShown}" }, .. payloads.Skip(1)];
            }

            var baseResponse = await RequestCompletionAsync(BuildOpenAiRequest(payloads), correlationId, stopwatch, cancellationToken);
            var finalResponse = ApplyOutputPolicy(baseResponse, filteredRequest, normalizedLang, correlationId);

            return AttachCitations(finalResponse, ragContext.Citations) with { SuggestsContact = suggestsContact };
        }
        finally
        {
            await DiscardAsync(earlyRetrieval, earlyRetrievalCancellation);
        }
    }

    private static ChatRequestDto WithLatestQuestion(ChatRequestDto request, ChatMessageDto latest, string question) =>
        request with
        {
            Messages = [.. request.Messages.Take(request.Messages.Count - 1), latest with { Content = question }]
        };

    /// <summary>The scope model may drop outer punctuation; that does not change what to retrieve.</summary>
    private static bool IsSameQuestion(string selected, string latest) =>
        string.Equals(selected.Trim(' ', '\n', '¿', '?', '¡', '!', '.'), latest.Trim(' ', '\n', '¿', '?', '¡', '!', '.'), StringComparison.Ordinal);

    /// <summary>Stops retrieval that is no longer needed. Does nothing once it has completed.</summary>
    private static async Task DiscardAsync(Task retrieval, CancellationTokenSource cancellation)
    {
        await cancellation.CancelAsync();
        await retrieval.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private static string? SelectProfessionalQuestion(string decision, string latestContent)
    {
        if (!decision.StartsWith('['))
        {
            return null;
        }

        string?[]? excerpts;
        try
        {
            excerpts = JsonSerializer.Deserialize<string?[]>(decision);
        }
        catch (JsonException)
        {
            return null;
        }

        if (excerpts is not { Length: > 0 })
        {
            return null;
        }

        // Only accept ordered excerpts from this turn. An invalid decision cannot pass the original question through.
        var offset = 0;
        foreach (var excerpt in excerpts)
        {
            if (string.IsNullOrWhiteSpace(excerpt))
            {
                return null;
            }

            var start = latestContent.IndexOf(excerpt, offset, StringComparison.Ordinal);
            if (start < 0)
            {
                return null;
            }

            offset = start + excerpt.Length;
        }

        return string.Join('\n', excerpts);
    }

    private async Task<ChatResponseDto> RequestCompletionAsync(
        OpenAiChatCompletionRequest requestBody,
        string correlationId,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        using var httpResponse = await SendWithRetryAsync(requestBody, correlationId, stopwatch, cancellationToken);
        var rawBody = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        return _responseProcessor.MapResponseOrThrow(rawBody, httpResponse, correlationId, stopwatch);
    }

    private OpenAiChatCompletionRequest BuildOpenAiRequest(
        IReadOnlyList<OpenAiChatMessagePayload> payloads, int? maxTokens = null, double? temperature = null) => new()
    {
        Model = _options.Model,
        Messages = payloads.Select(p => new OpenAiChatApiMessage { Role = p.Role, Content = p.Content }).ToList(),
        Temperature = temperature ?? _options.Temperature,
        MaxTokens = maxTokens ?? Math.Clamp(_options.MaxTokens, 1, 1024),
        // Preserve the previous chat's non-reasoning latency and output-token budget.
        ReasoningEffort = string.Equals(_options.Model, "gpt-6-luna", StringComparison.OrdinalIgnoreCase) ? "none" : null
    };

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        OpenAiChatCompletionRequest body,
        string correlationId,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        var resilienceContext = ResilienceContextPool.Shared.Get(cancellationToken);
        resilienceContext.Properties.Set(OpenAiChatHttpRetryPipeline.CorrelationIdProperty, correlationId);
        try
        {
            return await _openAi429RetryPipeline.ExecuteAsync(
                ctx => SendOnceAsync(body, correlationId, stopwatch, ctx.CancellationToken),
                resilienceContext);
        }
        finally
        {
            ResilienceContextPool.Shared.Return(resilienceContext);
        }
    }

    private async ValueTask<HttpResponseMessage> SendOnceAsync(
        OpenAiChatCompletionRequest body,
        string correlationId,
        Stopwatch stopwatch,
        CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(body, options: OpenAiChatJsonOptions.Request)
        };
        _headersApplier.Apply(httpRequest, _options);

        try
        {
            return await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex,
                "OpenAI request timed out. CorrelationId={CorrelationId} Model={Model} ElapsedMs={ElapsedMs}",
                correlationId, _options.Model, stopwatch.ElapsedMilliseconds);
            throw new OpenAiChatException(
                StatusCodes.Status504GatewayTimeout,
                new ErrorResponse(
                    "provider_timeout",
                    "The AI provider did not respond in time.",
                    new Dictionary<string, object?> { ["correlationId"] = correlationId }),
                ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex,
                "OpenAI HTTP failure. CorrelationId={CorrelationId} Model={Model}",
                correlationId, _options.Model);
            throw new OpenAiChatException(
                StatusCodes.Status502BadGateway,
                new ErrorResponse(
                    "provider_unreachable",
                    "Could not reach the AI provider.",
                    new Dictionary<string, object?> { ["correlationId"] = correlationId }),
                ex);
        }
    }

    private ChatResponseDto ApplyOutputPolicy(
        ChatResponseDto baseResponse,
        ChatRequestDto request,
        string normalizedLang,
        string correlationId)
    {
        var review = _outputPolicy.Review(baseResponse.Message, request, normalizedLang);
        if (!review.WasReplaced)
        {
            return baseResponse;
        }

        _logger.LogWarning(
            "Chat output violated policy; returning safe fallback. CorrelationId={CorrelationId} Reason={Reason}",
            correlationId,
            review.ViolationReason);

        return baseResponse with { Message = review.Message };
    }

    private static ChatResponseDto AttachCitations(ChatResponseDto response, IReadOnlyList<ChatCitationDto>? citations)
    {
        if (citations is null || citations.Count == 0)
        {
            return response;
        }

        return new ChatResponseDto(
            Id: response.Id,
            CreatedAt: response.CreatedAt,
            Message: response.Message,
            Citations: citations);
    }
}
