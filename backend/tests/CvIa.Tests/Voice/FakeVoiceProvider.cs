using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CvIa.Tests.Voice;

/// <summary>Local HTTP and WebSocket stand-in for the voice provider.</summary>
internal sealed class FakeVoiceProvider : IAsyncDisposable
{
    public const string ApiKey = "test-key";
    public const string Answer = "v=0\r\nfake-answer";

    private readonly WebApplication _app;
    private readonly Channel<JsonElement> _received = Channel.CreateUnbounded<JsonElement>();

    private FakeVoiceProvider(WebApplication app) => _app = app;

    public string BaseUrl { get; private set; } = "";
    public JsonElement SessionRequest { get; private set; }
    public int SessionsCreated { get; private set; }
    public int Attachments { get; private set; }
    public int Hangups { get; private set; }
    public HttpStatusCode CreateStatus { get; set; } = HttpStatusCode.Created;
    public bool RejectAttach { get; set; }

    /// <summary>Events sent on each new server connection, by connection number starting at 1.</summary>
    public Func<int, string[]> EventsOnAttach { get; set; } = _ => [];

    /// <summary>Drops the server connection with this number right after its events.</summary>
    public int DropConnection { get; set; }
    public double UsageSeconds { get; set; } = 42;

    public static async Task<FakeVoiceProvider> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        var provider = new FakeVoiceProvider(app);
        app.UseWebSockets();
        app.MapPost("/v1/live/sessions", provider.CreateAsync);
        app.MapPost("/v1/live/sessions/{id}/hangup", () => { provider.Hangups++; return Results.Ok(); });
        app.Map("/v1/live/sessions/{id}/attach", provider.AttachAsync);
        await app.StartAsync();
        provider.BaseUrl = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single() + "/v1";
        return provider;
    }

    public async Task<JsonElement> NextEventAsync(string type)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var received = await _received.Reader.ReadAsync(timeout.Token);
            if (received.GetProperty("type").GetString() == type)
            {
                return received;
            }
        }
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static bool IsAuthorized(HttpContext context) => context.Request.Headers.Authorization == $"Bearer {ApiKey}";

    private async Task CreateAsync(HttpContext context)
    {
        if (!IsAuthorized(context) || CreateStatus != HttpStatusCode.Created)
        {
            context.Response.StatusCode = (int)(IsAuthorized(context) ? CreateStatus : HttpStatusCode.Unauthorized);
            await context.Response.WriteAsync("""{"error":{"type":"invalid_request_error","code":"some_code","message":"secret detail"}}""");
            return;
        }

        using var body = await JsonDocument.ParseAsync(context.Request.Body);
        SessionRequest = body.RootElement.Clone();
        SessionsCreated++;
        context.Response.StatusCode = StatusCodes.Status201Created;
        await context.Response.WriteAsJsonAsync(new { session = new { id = "live_123" }, transport = new { type = "webrtc", sdp = Answer } });
    }

    private async Task AttachAsync(HttpContext context)
    {
        if (RejectAttach || !IsAuthorized(context))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var connection = ++Attachments;
        foreach (var payload in EventsOnAttach(connection))
        {
            await SendAsync(socket, payload);
        }

        if (connection == DropConnection)
        {
            socket.Abort();
            return;
        }

        var buffer = new byte[16 * 1024];
        try
        {
            while (true)
            {
                var part = await socket.ReceiveAsync(buffer, CancellationToken.None);
                if (part.MessageType == WebSocketMessageType.Close)
                {
                    return;
                }

                using var message = JsonDocument.Parse(buffer.AsMemory(0, part.Count));
                var received = message.RootElement.Clone();
                _received.Writer.TryWrite(received);
                if (received.GetProperty("type").GetString() == "session.close")
                {
                    await SendAsync(socket, ClosedEvent("close_requested", UsageSeconds));
                }
            }
        }
        catch (WebSocketException)
        {
            // The API ended the connection.
        }
    }

    public static string ClosedEvent(string reason, double seconds) =>
        JsonSerializer.Serialize(new { type = "session.closed", reason, usage = new { seconds } });

    private static Task SendAsync(WebSocket socket, string payload) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(payload), WebSocketMessageType.Text, true, CancellationToken.None);
}
