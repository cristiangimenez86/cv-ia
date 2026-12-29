namespace CvIa.Application.Contracts;

/// <param name="SuggestsContact">The visitor wants to arrange an interview, so the page shows the contact form.</param>
public sealed record ChatResponseDto(
    string Id,
    DateTimeOffset CreatedAt,
    ChatMessageDto Message,
    IReadOnlyList<ChatCitationDto>? Citations,
    bool SuggestsContact = false
);

