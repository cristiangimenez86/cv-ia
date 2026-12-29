using System.Text;
using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Contact;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace CvIa.Infrastructure.Contact;

/// <summary>Emails Cristian, and nobody else. The visitor's address is only used as Reply-To.</summary>
internal sealed class InterviewContactMailer(IOptions<InterviewContactOptions> options) : IInterviewContactMailer
{
    private const string LocalAddress = "local@example.test";
    private const int TimeoutMilliseconds = 30_000;
    private readonly InterviewContactOptions _options = options.Value;

    public async Task SendAsync(InterviewContact contact, CancellationToken cancellationToken)
    {
        using var message = BuildMessage(contact);
        if (!_options.UsesSmtp)
        {
            var directory = Directory.CreateDirectory(_options.PickupDirectory);
            await message.WriteToAsync(Path.Combine(directory.FullName, $"{contact.Id:N}.eml"), cancellationToken);
            return;
        }

        using var client = new SmtpClient { Timeout = TimeoutMilliseconds };
        // Credentials must never travel without TLS.
        var security = _options.SmtpPort == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(_options.SmtpHost, _options.SmtpPort, security, cancellationToken);
        await client.AuthenticateAsync(_options.SmtpUser, _options.SmtpPassword, cancellationToken);
        await client.SendAsync(new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    internal MimeMessage BuildMessage(InterviewContact contact)
    {
        var sender = _options.SmtpUser.Length > 0 ? _options.SmtpUser : LocalAddress;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("CV de Cristian", sender));
        message.To.Add(MailboxAddress.Parse(_options.Recipient.Length > 0 ? _options.Recipient : sender));
        message.ReplyTo.Add(new MailboxAddress(contact.Name, contact.Email));
        message.Subject = contact.Company.Length > 0
            ? $"Entrevista: {contact.Name}, {contact.Company}"
            : $"Entrevista: {contact.Name}";
        message.Body = new TextPart("plain") { Text = BuildText(contact) };
        return message;
    }

    private static string BuildText(InterviewContact contact)
    {
        var text = new StringBuilder("Alguien dejó sus datos en el chat del CV para coordinar una entrevista.\n\n");
        AddLine("Nombre", contact.Name);
        AddLine("Email", contact.Email);
        AddLine("Empresa", contact.Company);
        AddLine("Puesto", contact.Role);
        AddLine("Idioma del sitio", contact.Lang == SupportedLanguages.Spanish ? "español" : "inglés");
        if (contact.Message.Length > 0)
        {
            text.Append("\nMensaje:\n").Append(contact.Message).Append('\n');
        }

        text.Append("\nSi respondés este correo, le escribís directo a esa persona.\n");
        if (contact.Conversation.Length > 0)
        {
            text.Append("\n--- Conversación, enviada por el visitante ---\n\n").Append(contact.Conversation).Append('\n');
        }

        return text.ToString();

        void AddLine(string label, string value)
        {
            if (value.Length > 0)
            {
                text.Append(label).Append(": ").Append(value).Append('\n');
            }
        }
    }
}
