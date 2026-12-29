namespace CvIa.Application.Configuration;

/// <summary>Contact form for visitors who want to arrange an interview. It is hidden until mail delivery is configured.</summary>
public sealed class InterviewContactOptions
{
    public const string SectionName = "InterviewContact";

    /// <summary>Who is notified. Defaults to <see cref="SmtpUser"/>. Never taken from a request.</summary>
    public string Recipient { get; set; } = "";

    public string SmtpHost { get; set; } = "smtp.gmail.com";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUser { get; set; } = "";
    public string SmtpPassword { get; set; } = "";

    /// <summary>Local development only: without mail credentials, each email is written here as an <c>.eml</c> file.</summary>
    public string PickupDirectory { get; set; } = "";

    /// <summary>For one visitor, identified by network address, in a UTC day.</summary>
    public int MaxPerVisitorPerDay { get; set; } = 3;

    /// <summary>For all visitors in a UTC day.</summary>
    public int MaxPerDay { get; set; } = 20;

    public bool UsesSmtp => SmtpHost.Length > 0 && SmtpUser.Length > 0 && SmtpPassword.Length > 0;
    public bool IsAvailable => UsesSmtp || PickupDirectory.Length > 0;
}
