namespace CvIa.Application.Voice;

public interface IVoiceCallService
{
    bool IsAvailable { get; }

    /// <summary>
    /// Creates a call that the server already supervises and will end after <paramref name="maxDuration"/>.
    /// </summary>
    /// <exception cref="VoiceCallException">The call could not be created or supervised.</exception>
    Task<VoiceCall> StartAsync(string sdpOffer, string lang, TimeSpan maxDuration);
}

/// <param name="SdpAnswer">WebRTC answer for the browser that sent the offer.</param>
/// <param name="BilledSeconds">Completes when the call ends. Never faults.</param>
public sealed record VoiceCall(string SdpAnswer, Task<int> BilledSeconds);

public sealed class VoiceCallException(string message, int billedSeconds, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>Seconds that the provider may have billed even though the call did not start.</summary>
    public int BilledSeconds { get; } = billedSeconds;
}
