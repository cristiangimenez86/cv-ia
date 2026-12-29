namespace CvIa.Application.Contracts;

public sealed record InterviewContactAvailabilityDto(bool Available);

/// <param name="Conversation">Only present when the visitor chose to include it.</param>
/// <param name="Website">Hidden from people. A value means that a bot filled in the form.</param>
public sealed record InterviewContactRequestDto(
    string? Lang,
    string? Name,
    string? Email,
    string? Company = null,
    string? Role = null,
    string? Message = null,
    IReadOnlyList<ChatMessageDto>? Conversation = null,
    string? Website = null);
