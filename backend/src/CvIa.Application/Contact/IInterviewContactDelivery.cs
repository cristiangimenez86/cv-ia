namespace CvIa.Application.Contact;

public interface IInterviewContactDelivery
{
    /// <summary>Sends newly stored contacts now instead of at the next check.</summary>
    void Wake();
}
