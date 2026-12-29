using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;
using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Contact;
using CvIa.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CvIa.Api.Controllers;

[ApiController]
[Route("api/v1/interview-contacts")]
public sealed partial class InterviewContactController(
    IInterviewContactStore store,
    IInterviewContactDelivery delivery,
    InterviewContactLimiter limiter,
    IOptions<InterviewContactOptions> options,
    TimeProvider timeProvider,
    ILogger<InterviewContactController> logger) : ControllerBase
{
    private const int MaxNameChars = 100;
    private const int MaxEmailChars = 254;
    private const int MaxShortChars = 120;
    private const int MaxMessageChars = 2_000;
    private const int MaxConversationMessages = 40;
    private const int MaxConversationChars = 20_000;

    [HttpGet]
    public ActionResult<InterviewContactAvailabilityDto> GetAvailability() =>
        Ok(new InterviewContactAvailabilityDto(options.Value.IsAvailable));

    [HttpPost]
    [EnableRateLimiting(ApiConstants.ChatRateLimitPolicy)]
    public async Task<IActionResult> Create([FromBody] InterviewContactRequestDto? request, CancellationToken cancellationToken)
    {
        if (!options.Value.IsAvailable)
        {
            return Unavailable();
        }

        if (!string.IsNullOrEmpty(request?.Website))
        {
            // Bots get the usual answer so that they do not try something else.
            logger.LogInformation("Discarded an automated interview contact. TraceId={TraceId}", HttpContext.TraceIdentifier);
            return Accepted();
        }

        if (request is null || Validate(request) is not { } contact)
        {
            return BadRequest(new ErrorResponse("invalid_request", "Check the name, the email address and the length of each field."));
        }

        var visitor = VisitorAddress.Resolve(HttpContext);
        if (!limiter.TryAcquire(visitor))
        {
            return LimitReached();
        }

        var stored = false;
        try
        {
            stored = await store.TryAddAsync(contact, options.Value.MaxPerDay, cancellationToken);
        }
        catch (NpgsqlException)
        {
            logger.LogWarning("Interview contact could not be stored. TraceId={TraceId}", HttpContext.TraceIdentifier);
            return Unavailable();
        }
        finally
        {
            if (!stored)
            {
                limiter.Release(visitor);
            }
        }

        if (!stored)
        {
            return LimitReached();
        }

        delivery.Wake();
        return Accepted();
    }

    private InterviewContact? Validate(InterviewContactRequestDto request)
    {
        var name = SingleLine(request.Name);
        var email = request.Email?.Trim() ?? "";
        var company = SingleLine(request.Company);
        var role = SingleLine(request.Role);
        var message = MultiLine(request.Message);
        var conversation = request.Conversation ?? [];
        if (SupportedLanguages.TryNormalize(request.Lang) is not { } lang ||
            name.Length is 0 or > MaxNameChars ||
            !IsEmail(email) ||
            company.Length > MaxShortChars ||
            role.Length > MaxShortChars ||
            message.Length > MaxMessageChars ||
            conversation.Count > MaxConversationMessages ||
            conversation.Any(turn => turn?.Content is null) ||
            conversation.Sum(turn => turn.Content.Length) > MaxConversationChars)
        {
            return null;
        }

        var transcript = string.Join("\n\n", conversation.Select(turn =>
            $"{(string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "IA" : "Visitante")}: {MultiLine(turn.Content)}"));
        return new InterviewContact(
            Guid.NewGuid(), timeProvider.GetUtcNow(), lang, name, email, company, role, message, transcript);
    }

    /// <summary>These values reach mail headers, so line breaks and other control characters become spaces.</summary>
    private static string SingleLine(string? value) => Whitespace().Replace(value ?? "", " ").Trim();

    /// <summary>PostgreSQL rejects null characters and the rest have no use in plain text.</summary>
    private static string MultiLine(string? value) => ControlCharacters().Replace(value ?? "", "").Trim();

    private static bool IsEmail(string value) =>
        value.Length is > 0 and <= MaxEmailChars &&
        EmailShape().IsMatch(value) &&
        MailAddress.TryCreate(value, out var address) &&
        address.Address == value;

    [GeneratedRegex(@"[\s\p{C}]+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[\p{Cc}-[\n\t]]")]
    private static partial Regex ControlCharacters();

    [GeneratedRegex(@"\A[^\s@<>""(),;:\\\p{C}]+@[^\s@<>""(),;:\\\p{C}]+\.[^\s@<>""(),;:\\.\p{C}]{2,}\z")]
    private static partial Regex EmailShape();

    private ObjectResult Unavailable() =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new ErrorResponse("contact_unavailable", "The contact form is temporarily unavailable."));

    private ObjectResult LimitReached()
    {
        logger.LogWarning("Rejected interview contact: daily limit. TraceId={TraceId}", HttpContext.TraceIdentifier);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        Response.Headers.RetryAfter = Math.Ceiling((now.Date.AddDays(1) - now).TotalSeconds).ToString(CultureInfo.InvariantCulture);
        return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse("contact_limit", "The daily limit was reached."));
    }
}
