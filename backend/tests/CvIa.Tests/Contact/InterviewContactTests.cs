using System.Net;
using System.Net.Http.Json;
using CvIa.Api;
using CvIa.Application.Configuration;
using CvIa.Application.Contact;
using CvIa.Application.Contracts;
using CvIa.Infrastructure.Contact;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MimeKit;
using Xunit;

namespace CvIa.Tests.Contact;

public sealed class InterviewContactTests
{
    private const string Endpoint = "/api/v1/interview-contacts";
    private static readonly InterviewContactRequestDto Request = new("es", "Ana Pérez", "ana@example.com", "Acme", "Backend", "¿Hablamos?");
    private readonly RecordingMailer _mailer = new();

    [Fact]
    public async Task The_form_is_off_until_mail_is_configured()
    {
        await using var factory = CreateFactory(available: false);
        using var client = factory.CreateClient();

        Assert.False((await client.GetFromJsonAsync<InterviewContactAvailabilityDto>(Endpoint))!.Available);
        using var response = await client.PostAsJsonAsync(Endpoint, Request);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_contact_is_emailed_with_the_conversation_the_visitor_included()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var conversation = new[] { new ChatMessageDto("user", "Hola"), new ChatMessageDto("assistant", "¡Buenas!") };

        using var response = await client.PostAsJsonAsync(Endpoint, Request with { Name = " Ana\r\nBcc: x@y.com ", Conversation = conversation });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var contact = await _mailer.Sent.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("Ana Bcc: x@y.com", contact.Name);
        Assert.Equal("Visitante: Hola\n\nIA: ¡Buenas!", contact.Conversation);
    }

    public static TheoryData<InterviewContactRequestDto> InvalidRequests() => new()
    {
        Request with { Lang = "fr" },
        Request with { Name = " \n " },
        Request with { Name = new string('a', 101) },
        Request with { Email = null },
        Request with { Email = "ana" },
        Request with { Email = "ana@localhost" },
        Request with { Email = "a@example.com, b@example.com" },
        Request with { Email = "ana@example.com\r\nBcc: b@example.com" },
        Request with { Email = "Ana <ana@example.com>" },
        Request with { Company = new string('a', 121) },
        Request with { Message = new string('a', 2_001) },
        Request with { Conversation = [new ChatMessageDto("user", new string('a', 20_001))] },
        Request with { Conversation = [.. Enumerable.Repeat(new ChatMessageDto("user", "a"), 41)] },
        Request with { Conversation = [null!] },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Invalid_contacts_are_rejected(InterviewContactRequestDto request)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Endpoint, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(_mailer.Sent.IsCompleted);
    }

    [Fact]
    public async Task Bots_that_fill_in_the_hidden_field_are_ignored()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Endpoint, Request with { Website = "https://spam.example" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(await factory.Services.GetRequiredService<IInterviewContactStore>().GetDueAsync(DateTimeOffset.MaxValue, default));
        Assert.False(_mailer.Sent.IsCompleted);
    }

    [Fact]
    public async Task Each_visitor_and_the_day_have_a_limit()
    {
        await using var factory = CreateFactory(settings: [("InterviewContact:MaxPerVisitorPerDay", "2"), ("InterviewContact:MaxPerDay", "3")]);
        using var client = factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        foreach (var visitor in new[] { "203.0.113.1", "203.0.113.1", "203.0.113.1", "203.0.113.2", "203.0.113.3" })
        {
            var message = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = JsonContent.Create(Request) };
            message.Headers.Add(VisitorAddress.Header, visitor);
            using var response = await client.SendAsync(message);
            statuses.Add(response.StatusCode);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                Assert.NotNull(response.Headers.RetryAfter);
                Assert.Equal("contact_limit", (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
            }
        }

        Assert.Equal(
            [HttpStatusCode.Accepted, HttpStatusCode.Accepted, HttpStatusCode.TooManyRequests, HttpStatusCode.Accepted, HttpStatusCode.TooManyRequests],
            statuses);
    }

    [Fact]
    public async Task Failed_emails_are_kept_and_retried_later()
    {
        var clock = new ManualClock { Now = new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero) };
        var store = new MemoryInterviewContactStore();
        using var delivery = new InterviewContactDeliveryService(
            store, _mailer, Options.Create(new InterviewContactOptions()), clock, NullLogger<InterviewContactDeliveryService>.Instance);
        await store.TryAddAsync(Contact(clock.Now), 20, default);
        _mailer.Fails = true;

        await delivery.DeliverDueAsync(default);
        await delivery.DeliverDueAsync(default);
        Assert.Equal(1, _mailer.Attempts);

        _mailer.Fails = false;
        clock.Now = clock.Now.AddMinutes(1);
        await delivery.DeliverDueAsync(default);
        await delivery.DeliverDueAsync(default);
        Assert.Equal(2, _mailer.Attempts);
        Assert.True(_mailer.Sent.IsCompleted);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 8)]
    [InlineData(500, 360)]
    public void Retries_wait_longer_each_time(int attempts, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), InterviewContactDeliveryService.RetryDelay(attempts));

    [Fact]
    public void The_email_goes_only_to_the_configured_recipient()
    {
        var mailer = new InterviewContactMailer(Options.Create(new InterviewContactOptions
        {
            Recipient = "owner@example.com", SmtpUser = "sender@example.com", SmtpPassword = "test"
        }));

        using var message = mailer.BuildMessage(Contact(DateTimeOffset.UtcNow));

        Assert.Equal("owner@example.com", Assert.IsType<MailboxAddress>(Assert.Single(message.To)).Address);
        Assert.Equal("ana@example.com", Assert.IsType<MailboxAddress>(Assert.Single(message.ReplyTo)).Address);
        Assert.Empty(message.Cc);
        Assert.Equal("Entrevista: Ana, Acme", message.Subject);
        Assert.Contains("¿Hablamos?", message.TextBody);
        Assert.DoesNotContain("Conversación", message.TextBody);
        Assert.Null(message.HtmlBody);
    }

    private static InterviewContact Contact(DateTimeOffset createdAt) =>
        new(Guid.NewGuid(), createdAt, "es", "Ana", "ana@example.com", "Acme", "", "¿Hablamos?", "");

    private WebApplicationFactory<Program> CreateFactory(bool available = true, (string Key, string Value)[]? settings = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("OpenAiChat:UseStubChatService", "true");
            builder.UseSetting("OpenAiChat:ApiKey", "");
            builder.UseSetting("InterviewContact:SmtpPassword", "");
            builder.UseSetting("InterviewContact:PickupDirectory", available ? "unused" : "");
            foreach (var (key, value) in settings ?? [])
            {
                builder.UseSetting(key, value);
            }

            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<IInterviewContactMailer>(_mailer)));
        });

    private sealed class RecordingMailer : IInterviewContactMailer
    {
        private readonly TaskCompletionSource<InterviewContact> _sent = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<InterviewContact> Sent => _sent.Task;
        public bool Fails { get; set; }
        public int Attempts { get; private set; }

        public Task SendAsync(InterviewContact contact, CancellationToken cancellationToken)
        {
            Attempts++;
            if (Fails)
            {
                throw new IOException("mail server down");
            }

            _sent.TrySetResult(contact);
            return Task.CompletedTask;
        }
    }

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
