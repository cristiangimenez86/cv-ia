namespace CvIa.Application.Contact;

/// <summary>Details left by a visitor. They are personal data: never log them.</summary>
public sealed record InterviewContact(
    Guid Id,
    DateTimeOffset CreatedAt,
    string Lang,
    string Name,
    string Email,
    string Company,
    string Role,
    string Message,
    string Conversation,
    int Attempts = 0);
