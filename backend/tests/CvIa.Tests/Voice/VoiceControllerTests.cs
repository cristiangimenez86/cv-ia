using System.Net;
using System.Net.Http.Json;
using CvIa.Api;
using CvIa.Application.Configuration;
using CvIa.Application.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace CvIa.Tests.Voice;

public sealed class VoiceControllerTests : IAsyncLifetime
{
    private const string Endpoint = "/api/v1/voice/sessions";
    private static readonly VoiceSessionRequestDto Request = new("es", "v=0\r\nm=audio 9 UDP/TLS/RTP/SAVPF 111\r\n");
    private FakeVoiceProvider _provider = null!;

    public async Task InitializeAsync() => _provider = await FakeVoiceProvider.StartAsync();
    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task Voice_is_unavailable_without_a_provider_key()
    {
        await using var factory = new StubOpenAiWebApplicationFactory();
        using var client = factory.CreateClient();

        var availability = await client.GetFromJsonAsync<VoiceAvailabilityDto>(Endpoint);
        using var response = await client.PostAsJsonAsync(Endpoint, Request);

        Assert.False(availability!.Available);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Starting_a_call_returns_only_the_answer_and_its_limit()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Endpoint, Request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("live_123", body);
        Assert.DoesNotContain(FakeVoiceProvider.ApiKey, body);
        var session = await response.Content.ReadFromJsonAsync<VoiceSessionResponseDto>();
        Assert.Equal(new VoiceSessionResponseDto(FakeVoiceProvider.Answer, 900), session);
    }

    [Theory]
    [InlineData("fr", "v=0\r\nm=audio 9\r\n")]
    [InlineData("es", "not an offer")]
    [InlineData("es", "v=0\r\nm=audio 9\r\nm=video 9\r\n")]
    public async Task Invalid_offers_never_reach_the_provider(string lang, string sdp)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Endpoint, new VoiceSessionRequestDto(lang, sdp));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, _provider.SessionsCreated);
    }

    [Fact]
    public async Task Daily_time_is_shared_by_all_visitors()
    {
        await using var factory = CreateFactory(("VoiceChat:MaxSecondsPerDay", "200"));
        using var client = factory.CreateClient();
        using var first = await client.PostAsJsonAsync(Endpoint, Request);

        using var second = await client.PostAsJsonAsync(Endpoint, Request);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.NotNull(second.Headers.RetryAfter);
        Assert.Equal("voice_daily_limit", (await second.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
        Assert.Equal(1, _provider.SessionsCreated);
    }

    [Fact]
    public async Task Simultaneous_calls_are_limited()
    {
        await using var factory = CreateFactory(("VoiceChat:MaxConcurrentCalls", "1"));
        using var client = factory.CreateClient();
        using var first = await client.PostAsJsonAsync(Endpoint, Request);

        using var second = await client.PostAsJsonAsync(Endpoint, Request);

        Assert.Equal("voice_busy", (await second.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Provider_failures_are_not_described_to_the_visitor()
    {
        _provider.CreateStatus = HttpStatusCode.Unauthorized;
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Endpoint, Request);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("voice_unavailable", (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
        Assert.DoesNotContain("secret detail", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unused_time_returns_to_the_day_it_was_reserved_on()
    {
        var clock = new ManualClock { Now = new DateTimeOffset(2026, 12, 29, 23, 0, 0, TimeSpan.Zero) };
        using var capacity = new VoiceCapacity(
            Options.Create(new VoiceChatOptions { MaxSecondsPerDay = 360 }), Options.Create(new RagOptions()), clock);
        async Task<VoiceCapacity.Reservation?> Reserve(int seconds) =>
            (await capacity.TryReserveAsync(seconds, Guid.NewGuid().ToString(), default)).Reservation;
        var first = await Reserve(180);
        var second = await Reserve(180);
        Assert.Null(await Reserve(180));

        await capacity.SettleAsync(first!, 0);
        Assert.NotNull(await Reserve(180));
        Assert.Null(await Reserve(180));

        clock.Now = clock.Now.AddHours(2);
        Assert.NotNull(await Reserve(360));
        await capacity.SettleAsync(second!, 0);
        Assert.Null(await Reserve(1));
    }

    [Fact]
    public async Task One_visitor_cannot_use_the_time_of_the_others()
    {
        await using var factory = CreateFactory(("VoiceChat:MaxSecondsPerVisitorPerDay", "200"));
        using var client = factory.CreateClient();
        using var first = await StartFromAsync(client, "203.0.113.10");
        using var repeated = await StartFromAsync(client, "203.0.113.10");
        using var other = await StartFromAsync(client, "203.0.113.11");

        Assert.Equal(200, (await first.Content.ReadFromJsonAsync<VoiceSessionResponseDto>())!.MaxSeconds);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, repeated.StatusCode);
        Assert.NotNull(repeated.Headers.RetryAfter);
        Assert.Equal("voice_visitor_limit", (await repeated.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task Visitors_without_a_valid_address_share_one_limit()
    {
        await using var factory = CreateFactory(("VoiceChat:MaxSecondsPerVisitorPerDay", "200"));
        using var client = factory.CreateClient();
        using var first = await StartFromAsync(client, "made up 1");
        using var second = await StartFromAsync(client, "made up 2");

        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task Visitor_time_is_returned_when_unused_or_when_the_shared_limit_rejects_the_call()
    {
        using var capacity = new VoiceCapacity(
            Options.Create(new VoiceChatOptions { MaxSecondsPerDay = 360, MaxSecondsPerVisitorPerDay = 200 }),
            Options.Create(new RagOptions()), TimeProvider.System);
        var (first, _) = await capacity.TryReserveAsync(180, "a", default);
        Assert.Equal(VoiceCapacity.Limit.Visitor, (await capacity.TryReserveAsync(180, "a", default)).Reached);
        await capacity.SettleAsync(first!, 15);
        var (again, _) = await capacity.TryReserveAsync(180, "a", default);
        Assert.NotNull(again);

        var (other, _) = await capacity.TryReserveAsync(150, "b", default);
        Assert.Equal(VoiceCapacity.Limit.Everyone, (await capacity.TryReserveAsync(180, "c", default)).Reached);
        await capacity.SettleAsync(other!, 15);
        Assert.Equal(150, (await capacity.TryReserveAsync(200, "c", default)).Reservation!.Seconds);
    }

    [Fact]
    public async Task A_call_lasts_what_is_left_for_the_visitor_or_for_the_day()
    {
        using var capacity = new VoiceCapacity(
            Options.Create(new VoiceChatOptions { MaxSecondsPerDay = 1500 }), Options.Create(new RagOptions()), TimeProvider.System);
        async Task<(int Seconds, VoiceCapacity.Limit Reached)> Use(string visitor, int used)
        {
            var (reservation, reached) = await capacity.TryReserveAsync(900, visitor, default);
            if (reservation is not null)
            {
                await capacity.SettleAsync(reservation, used);
            }

            return (reservation?.Seconds ?? 0, reached);
        }

        Assert.Equal((900, VoiceCapacity.Limit.None), await Use("a", 100));
        Assert.Equal((800, VoiceCapacity.Limit.None), await Use("a", 741));
        Assert.Equal((0, VoiceCapacity.Limit.Visitor), await Use("a", 0));
        Assert.Equal((659, VoiceCapacity.Limit.None), await Use("b", 600));
        Assert.Equal((0, VoiceCapacity.Limit.Everyone), await Use("c", 0));
        Assert.Equal((0, VoiceCapacity.Limit.Everyone), await Use("b", 0));
    }

    [Theory]
    [InlineData("203.0.113.10", "203.0.113.10")]
    [InlineData("::ffff:203.0.113.10", "203.0.113.10")]
    [InlineData("2001:db8:1:2:aaaa::1", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:2:bbbb::9", "2001:db8:1:2::")]
    public void Addresses_of_one_connection_count_as_one_visitor(string address, string expected) =>
        Assert.Equal(expected, VisitorAddress.Normalize(IPAddress.Parse(address)));

    private static Task<HttpResponseMessage> StartFromAsync(HttpClient client, string address)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = JsonContent.Create(Request) };
        message.Headers.TryAddWithoutValidation(VisitorAddress.Header, address);
        return client.SendAsync(message);
    }

    private WebApplicationFactory<Program> CreateFactory(params (string Key, string Value)[] settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("OpenAiChat:UseStubChatService", "true");
            builder.UseSetting("OpenAiChat:ApiKey", FakeVoiceProvider.ApiKey);
            builder.UseSetting("OpenAiChat:BaseUrl", _provider.BaseUrl);
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
