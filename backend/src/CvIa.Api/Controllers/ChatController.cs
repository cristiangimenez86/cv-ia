using System.Globalization;
using CvIa.Application;
using CvIa.Application.Contracts;
using CvIa.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.RateLimiting;
using Npgsql;

namespace CvIa.Api.Controllers;

[ApiController]
[Route("api/v1/chat/completions")]
public sealed class ChatController(
    IChatCompletionService chatCompletionService,
    ChatCapacity capacity,
    ILogger<ChatController> logger) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(ApiConstants.ChatRateLimitPolicy)]
    [RequestTimeout("Chat")]
    public async Task<ActionResult<ChatResponseDto>> Complete([FromBody] ChatRequestDto? request, CancellationToken cancellationToken)
    {
        var validationError = ValidateRequest(request);
        if (validationError is not null)
        {
            return BadRequest(validationError);
        }

        using var concurrency = capacity.AcquireConcurrency();
        if (!concurrency.IsAcquired)
        {
            Response.Headers.RetryAfter = "2";
            return LimitReached("chat_concurrency_limit");
        }

        try
        {
            var retryAfter = await capacity.AcquireDailyRequestAsync(cancellationToken);
            if (retryAfter is { } wait)
            {
                Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                return LimitReached("chat_daily_limit");
            }

            logger.LogInformation("Processing chat completion request with {MessageCount} message(s)", request!.Messages.Count);
            var response = await chatCompletionService.CompleteAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (NpgsqlException)
        {
            logger.LogWarning("Chat database unavailable. TraceId={TraceId}", HttpContext.TraceIdentifier);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ErrorResponse("chat_unavailable", "Chat is temporarily unavailable."));
        }
        catch (OpenAiChatException ex)
        {
            return StatusCode(ex.StatusCode, ex.Error);
        }
    }

    private ObjectResult LimitReached(string code)
    {
        logger.LogWarning("Rejected chat request. Code={Code} TraceId={TraceId}", code, HttpContext.TraceIdentifier);
        return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse(code, "Chat capacity reached. Please retry later."));
    }

    private ErrorResponse? ValidateRequest(ChatRequestDto? request)
    {
        if (request is null)
        {
            return new ErrorResponse("invalid_request", "Request body is required.");
        }

        if (SupportedLanguages.TryNormalize(request.Lang) is null)
        {
            return new ErrorResponse("invalid_request", "The 'lang' field must be 'en' or 'es'.");
        }

        if (request.Messages is null || request.Messages.Count == 0)
        {
            return new ErrorResponse("invalid_request", "The 'messages' field must contain at least one message.");
        }

        if (request.Messages.Any(message => message is null || string.IsNullOrWhiteSpace(message.Content) ||
                (!string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(message.Role, "assistant", StringComparison.OrdinalIgnoreCase))) ||
            !string.Equals(request.Messages[^1].Role, "user", StringComparison.OrdinalIgnoreCase))
        {
            return new ErrorResponse("invalid_request", "Provide user and assistant messages ending with a user message.");
        }

        return null;
    }
}
