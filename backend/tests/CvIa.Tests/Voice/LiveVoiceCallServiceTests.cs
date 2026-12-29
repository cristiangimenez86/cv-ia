using System.Net;
using System.Text.Json;
using CvIa.Application.Configuration;
using CvIa.Application.Voice;
using CvIa.Infrastructure.OpenAi;
using CvIa.Infrastructure.Services;
using CvIa.Infrastructure.Voice;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CvIa.Tests.Voice;

public sealed class LiveVoiceCallServiceTests : IAsyncLifetime
{
    private static readonly TimeSpan LongCall = TimeSpan.FromMinutes(3);
    private readonly CancellationTokenSource _stopping = new();
    private FakeVoiceProvider _provider = null!;

    public async Task InitializeAsync() => _provider = await FakeVoiceProvider.StartAsync();
    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task Session_restricts_what_the_browser_can_send_and_see()
    {
        await StartAsync(LongCall);

        var session = _provider.SessionRequest.GetProperty("session");
        var permissions = session.GetProperty("client").GetProperty("data_channel");
        Assert.Equal(["session.close"], permissions.GetProperty("allowed_client_events").EnumerateArray().Select(e => e.GetString()!));
        var visible = permissions.GetProperty("allowed_server_events").EnumerateArray().Select(e => e.GetProperty("type").GetString()!).ToArray();
        Assert.Contains("session.output_transcript.delta", visible);
        Assert.DoesNotContain("session.started", visible);
        Assert.DoesNotContain("session.closed", visible);
        Assert.False(session.GetProperty("store").GetBoolean());
        Assert.Equal("hornero", session.GetProperty("audio").GetProperty("output").GetProperty("voice").GetString());
        Assert.Equal("gpt-live-1.2", session.GetProperty("model").GetString());
        Assert.Contains("versión con IA de Cristian", session.GetProperty("input")[0].GetProperty("content")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task English_calls_use_the_english_voice_and_greeting()
    {
        await StartAsync(LongCall, "en");

        var session = _provider.SessionRequest.GetProperty("session");
        Assert.Equal("meridian", session.GetProperty("audio").GetProperty("output").GetProperty("voice").GetString());
        Assert.Contains("AI version of Cristian", session.GetProperty("input")[0].GetProperty("content")[0].GetProperty("text").GetString());
        Assert.Contains("This call is in English", session.GetProperty("instructions").GetString());
    }

    [Fact]
    public async Task Server_closes_the_call_at_its_limit_and_reports_provider_usage()
    {
        var call = await StartAsync(TimeSpan.FromSeconds(1));

        await _provider.NextEventAsync("session.close");
        Assert.Equal(42, await FinishAsync(call));
        Assert.Equal(0, _provider.Hangups);
    }

    [Fact]
    public async Task Short_calls_are_charged_the_creation_minimum()
    {
        _provider.EventsOnAttach = _ => [FakeVoiceProvider.ClosedEvent("remote_hangup", 3)];

        var call = await StartAsync(LongCall);

        Assert.Equal(LiveVoiceCallService.MinimumBilledSeconds, await FinishAsync(call));
    }

    [Fact]
    public async Task Answer_is_withheld_when_the_call_cannot_be_supervised()
    {
        _provider.RejectAttach = true;

        var error = await Assert.ThrowsAsync<VoiceCallException>(() => StartAsync(LongCall));

        Assert.Equal(LiveVoiceCallService.MinimumBilledSeconds, error.BilledSeconds);
        Assert.Equal(1, _provider.Hangups);
    }

    [Fact]
    public async Task Rejected_session_is_not_charged()
    {
        _provider.CreateStatus = HttpStatusCode.BadRequest;

        var error = await Assert.ThrowsAsync<VoiceCallException>(() => StartAsync(LongCall));

        Assert.Equal(0, error.BilledSeconds);
        Assert.DoesNotContain("secret detail", error.ToString());
    }

    [Fact]
    public async Task Dropped_server_connection_is_restored_and_the_limit_still_applies()
    {
        _provider.DropConnection = 1;

        var call = await StartAsync(TimeSpan.FromSeconds(1));

        await _provider.NextEventAsync("session.close");
        Assert.Equal(42, await FinishAsync(call));
        Assert.Equal(2, _provider.Attachments);
    }

    [Fact]
    public async Task Delegation_is_answered_so_the_visitor_is_not_left_waiting()
    {
        _provider.EventsOnAttach = _ => ["""{"type":"session.delegation.created","delegation":{"id":"item_7","type":"delegation","target":"client"}}"""];

        await StartAsync(LongCall);

        var reply = await _provider.NextEventAsync("session.thinking.append");
        Assert.Equal("item_7", reply.GetProperty("delegation_id").GetString());
    }

    [Fact]
    public async Task Stopping_the_api_closes_running_calls()
    {
        var call = await StartAsync(LongCall);

        await _stopping.CancelAsync();

        await _provider.NextEventAsync("session.close");
        Assert.Equal(42, await FinishAsync(call));
    }

    [Theory]
    [InlineData("es", "Rosario", "¿Tomás mate?")]
    [InlineData("en", "This call is in English", "Interview")]
    public void Instructions_fit_the_provider_limit_and_carry_the_rules_and_the_content(string lang, string expected, string content)
    {
        var instructions = CreatePromptBuilder().BuildInstructions(lang);

        Assert.InRange(instructions.Length, 20_000, VoicePromptBuilder.MaxChars);
        Assert.Contains(expected, instructions, StringComparison.Ordinal);
        Assert.Contains(content, instructions, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Never commit Cristian to anything", instructions, StringComparison.Ordinal);
        Assert.Contains("Never make up an anecdote", instructions, StringComparison.Ordinal);
    }

    private static Task<int> FinishAsync(VoiceCall call) => call.BilledSeconds.WaitAsync(TimeSpan.FromSeconds(15));

    private Task<VoiceCall> StartAsync(TimeSpan maxDuration, string lang = "es")
    {
        var lifetime = new Mock<IHostApplicationLifetime>();
        lifetime.Setup(l => l.ApplicationStopping).Returns(_stopping.Token);
        var service = new LiveVoiceCallService(
            new ServiceCollection().AddHttpClient().BuildServiceProvider().GetRequiredService<IHttpClientFactory>(),
            Options.Create(new OpenAiChatOptions { ApiKey = FakeVoiceProvider.ApiKey, BaseUrl = _provider.BaseUrl }),
            Options.Create(new VoiceChatOptions()),
            new OpenAiHttpRequestHeadersApplier(),
            CreatePromptBuilder(),
            lifetime.Object,
            NullLogger<LiveVoiceCallService>.Instance);
        return service.StartAsync("v=0\r\nm=audio 9\r\n", lang, maxDuration);
    }

    [Theory]
    [InlineData("es", "formulario")]
    [InlineData("en", "form")]
    public void Voice_mentions_the_contact_form_only_when_it_is_available(string lang, string word)
    {
        var sentence = $"shows a short form (\"{word}\")";
        var available = CreatePromptBuilder(new InterviewContactOptions { PickupDirectory = "mail" }).BuildInstructions(lang);

        Assert.Contains(sentence, available);
        Assert.DoesNotContain(sentence, CreatePromptBuilder().BuildInstructions(lang));
    }

    private static VoicePromptBuilder CreatePromptBuilder(InterviewContactOptions? contactOptions = null)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(root!.FullName, "content", "es")))
        {
            root = root.Parent;
        }

        var environment = new Mock<IHostEnvironment>();
        environment.Setup(e => e.ContentRootPath).Returns(root.FullName);
        var options = Options.Create(new CvApiOptions { MarkdownContentRoot = "content" });
        var store = new CvMarkdownContentStore();
        new CvMarkdownContentStartupLoader(store, options, environment.Object, NullLogger<CvMarkdownContentStartupLoader>.Instance)
            .StartAsync(CancellationToken.None).GetAwaiter().GetResult();
        return new VoicePromptBuilder(store, options, environment.Object, Options.Create(contactOptions ?? new InterviewContactOptions()));
    }
}
