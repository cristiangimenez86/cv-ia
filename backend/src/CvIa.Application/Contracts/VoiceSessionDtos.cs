namespace CvIa.Application.Contracts;

public sealed record VoiceAvailabilityDto(bool Available, int MaxSeconds);

public sealed record VoiceSessionRequestDto(string Lang, string Sdp);

public sealed record VoiceSessionResponseDto(string Sdp, int MaxSeconds);
