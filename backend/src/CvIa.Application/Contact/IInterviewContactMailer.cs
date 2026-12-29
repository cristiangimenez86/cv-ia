namespace CvIa.Application.Contact;

public interface IInterviewContactMailer
{
    Task SendAsync(InterviewContact contact, CancellationToken cancellationToken);
}
