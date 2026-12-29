using System.Globalization;
using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Contracts;
using CvIa.Application.Voice;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace CvIa.Api.Controllers;

[ApiController]
[Route("api/v1/voice/sessions")]
public sealed class VoiceController(
    IVoiceCallService voiceCalls,
    VoiceCapacity capacity,
    IOptions<VoiceChatOptions> options,
    ILogger<VoiceController> logger) : ControllerBase
{
    private const int MaxSdpChars = 32_000;

    private int MaxCallSeconds => Math.Max(15, options.Value.MaxCallSeconds);

    [HttpGet]
    public ActionResult<VoiceAvailabilityDto> GetAvailability() =>
        Ok(new VoiceAvailabilityDto(voiceCalls.IsAvailable, MaxCallSeconds));

    [HttpPost]
    [EnableRateLimiting(ApiConstants.ChatRateLimitPolicy)]
    public async Task<ActionResult<VoiceSessionResponseDto>> Start([FromBody] VoiceSessionRequestDto? request, CancellationToken cancellationToken)
    {
        if (!voiceCalls.IsAvailable)
        {
            return Unavailable();
        }

        if (request is null || SupportedLanguages.TryNormalize(request.Lang) is not { } lang)
        {
            return BadRequest(new ErrorResponse("invalid_request", "The 'lang' field must be 'en' or 'es'."));
        }

        if (!IsAudioOffer(request.Sdp))
        {
            return BadRequest(new ErrorResponse("invalid_request", "The 'sdp' field must be an audio-only WebRTC offer."));
        }

        if (!capacity.TryEnterCall())
        {
            return LimitReached("voice_busy", TimeSpan.FromSeconds(30));
        }

        VoiceCapacity.Reservation? reservation = null;
        VoiceCall? call = null;
        var billedSeconds = 0;
        try
        {
            (reservation, var limit) = await capacity.TryReserveAsync(
                MaxCallSeconds, VisitorAddress.Resolve(HttpContext), cancellationToken);
            if (reservation is null)
            {
                return LimitReached(
                    limit == VoiceCapacity.Limit.Visitor ? "voice_visitor_limit" : "voice_daily_limit", capacity.UntilNextDay());
            }

            // Not tied to the request: a session that is already created must end up supervised.
            call = await voiceCalls.StartAsync(request.Sdp, lang, TimeSpan.FromSeconds(reservation.Seconds));
            return Ok(new VoiceSessionResponseDto(call.SdpAnswer, reservation.Seconds));
        }
        catch (VoiceCallException ex)
        {
            billedSeconds = ex.BilledSeconds;
            logger.LogWarning(ex, "Voice call could not start. TraceId={TraceId}", HttpContext.TraceIdentifier);
            return Unavailable();
        }
        catch (NpgsqlException)
        {
            logger.LogWarning("Voice allowance unavailable. TraceId={TraceId}", HttpContext.TraceIdentifier);
            return Unavailable();
        }
        finally
        {
            _ = FinishAsync(call?.BilledSeconds ?? Task.FromResult(billedSeconds), reservation);
        }
    }

    private async Task FinishAsync(Task<int> billedSeconds, VoiceCapacity.Reservation? reservation)
    {
        try
        {
            var seconds = await billedSeconds;
            if (reservation is not null)
            {
                await capacity.SettleAsync(reservation, seconds);
            }
        }
        catch (Exception ex)
        {
            // The full reservation stays charged, which only makes the daily limit stricter.
            logger.LogWarning(ex, "Could not return unused voice time.");
        }
        finally
        {
            capacity.LeaveCall();
        }
    }

    /// <summary>Video is rejected because the provider charges more for it.</summary>
    private static bool IsAudioOffer(string? sdp) =>
        sdp is { Length: > 0 and <= MaxSdpChars } &&
        sdp.StartsWith("v=0", StringComparison.Ordinal) &&
        sdp.Contains("\nm=audio ", StringComparison.Ordinal) &&
        !sdp.Contains("\nm=video ", StringComparison.Ordinal);

    private ObjectResult Unavailable() =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new ErrorResponse("voice_unavailable", "Voice calls are temporarily unavailable."));

    private ObjectResult LimitReached(string code, TimeSpan retryAfter)
    {
        logger.LogWarning("Rejected voice call. Code={Code} TraceId={TraceId}", code, HttpContext.TraceIdentifier);
        Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse(code, "Voice capacity reached. Please retry later."));
    }
}
