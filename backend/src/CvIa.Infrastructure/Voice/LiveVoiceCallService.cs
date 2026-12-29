using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Voice;
using CvIa.Infrastructure.OpenAi;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Voice;

/// <summary>
/// Creates voice sessions and keeps a server connection to each one. The browser gets its answer only after that
/// connection is open, so a call that the server cannot end never starts.
/// </summary>
public sealed class LiveVoiceCallService(
    IHttpClientFactory httpClientFactory,
    IOptions<OpenAiChatOptions> openAiOptions,
    IOptions<VoiceChatOptions> voiceOptions,
    IOpenAiHttpRequestHeadersApplier headersApplier,
    VoicePromptBuilder promptBuilder,
    IHostApplicationLifetime lifetime,
    ILogger<LiveVoiceCallService> logger) : IVoiceCallService, IHostedService
{
    internal const string HttpClientName = "voice";

    /// <summary>Creating a WebRTC session bills this much, credited against the length of the call.</summary>
    internal const int MinimumBilledSeconds = 15;

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan AttachTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan[] AttachRetryDelays = [TimeSpan.FromMilliseconds(300), TimeSpan.FromSeconds(1)];

    private readonly OpenAiChatOptions _openAi = openAiOptions.Value;
    private readonly VoiceChatOptions _voice = voiceOptions.Value;
    private readonly ConcurrentDictionary<string, Task> _calls = new(StringComparer.Ordinal);

    public bool IsAvailable => !string.IsNullOrWhiteSpace(_openAi.ApiKey);

    public async Task<VoiceCall> StartAsync(string sdpOffer, string lang, TimeSpan maxDuration)
    {
        var (sessionId, answer) = await CreateSessionAsync(sdpOffer, lang);
        var socket = await AttachAsync(sessionId);
        if (socket is null)
        {
            await HangUpAsync(sessionId);
            throw new VoiceCallException("The voice session could not be supervised.", MinimumBilledSeconds);
        }

        var supervisor = new VoiceCallSupervisor(
            maxDuration,
            TimeSpan.FromSeconds(Math.Max(10, _voice.InactivitySeconds)),
            () => AttachAsync(sessionId),
            () => HangUpAsync(sessionId),
            logger);
        var billed = Task.Run(() => supervisor.RunAsync(socket, lifetime.ApplicationStopping));
        _calls[sessionId] = billed;
        _ = billed.ContinueWith(_ => _calls.TryRemove(sessionId, out Task? _), TaskScheduler.Default);
        return new VoiceCall(answer, billed);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Gives running calls the chance to close, since the provider would otherwise keep them open.</summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.WhenAll(_calls.Values).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Stopped with {Count} voice call(s) still closing.", _calls.Count);
        }
    }

    private async Task<(string SessionId, string Answer)> CreateSessionAsync(string sdpOffer, string lang)
    {
        string instructions;
        try
        {
            instructions = promptBuilder.BuildInstructions(lang);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            throw new VoiceCallException("The voice instructions could not be built.", billedSeconds: 0, ex);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "live/sessions")
        {
            Content = JsonContent.Create(BuildRequest(sdpOffer, instructions, lang))
        };
        headersApplier.Apply(request, _openAi);

        using var timeout = new CancellationTokenSource(RequestTimeout);
        try
        {
            using var response = await CreateClient().SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                var (type, code) = await ReadErrorAsync(response, timeout.Token);
                logger.LogWarning("Voice session rejected. Status={Status} Type={Type} Code={Code}", (int)response.StatusCode, type, code);
                throw new VoiceCallException("The voice provider rejected the session.", billedSeconds: 0);
            }

            using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(timeout.Token), cancellationToken: timeout.Token);
            var sessionId = body.RootElement.GetProperty("session").GetProperty("id").GetString();
            var answer = body.RootElement.GetProperty("transport").GetProperty("sdp").GetString();
            return string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(answer)
                ? throw new VoiceCallException("The voice provider returned an incomplete session.", MinimumBilledSeconds)
                : (sessionId, answer);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // The session may exist even though its response was lost.
            throw new VoiceCallException("The voice session could not be created.", MinimumBilledSeconds, ex);
        }
    }

    private object BuildRequest(string sdpOffer, string instructions, string lang) => new
    {
        session = new
        {
            model = _voice.Model,
            instructions,
            store = false,
            audio = new { output = new { voice = SupportedLanguages.NormalizeOrDefault(lang) == SupportedLanguages.Spanish ? _voice.Voice : _voice.EnglishVoice } },
            delegation = new { type = "client" },
            client = new
            {
                data_channel = new
                {
                    // Without this list a visitor could append instructions from the browser console.
                    allowed_client_events = new[] { "session.close" },
                    // session.started and session.closed are left out because they can include the configuration.
                    allowed_server_events = new object[]
                    {
                        new { type = "session.input_transcript.delta" },
                        new { type = "session.output_transcript.delta" },
                        new { type = "error" }
                    }
                }
            },
            input = new[]
            {
                new { type = "message", role = "developer", content = new[] { new { type = "input_text", text = VoicePromptBuilder.BuildGreeting(lang) } } }
            }
        },
        transport = new { type = "webrtc", sdp = sdpOffer }
    };

    private async Task<ClientWebSocket?> AttachAsync(string sessionId)
    {
        for (var attempt = 0; ; attempt++)
        {
            var socket = new ClientWebSocket();
            try
            {
                ApplyHeaders(socket);
                socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(10);
                socket.Options.KeepAliveTimeout = TimeSpan.FromSeconds(10);
                using var timeout = new CancellationTokenSource(AttachTimeout);
                await socket.ConnectAsync(BuildAttachUri(sessionId), timeout.Token);
                return socket;
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or HttpRequestException)
            {
                socket.Dispose();
                logger.LogWarning("Could not attach to the voice session. Attempt={Attempt} Reason={Reason}", attempt + 1, ex.Message);
                if (attempt == AttachRetryDelays.Length)
                {
                    return null;
                }

                await Task.Delay(AttachRetryDelays[attempt]);
            }
        }
    }

    /// <summary>Last resort when the server connection is gone. The provider documents this endpoint for SIP calls only.</summary>
    private async Task HangUpAsync(string sessionId)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"live/sessions/{Uri.EscapeDataString(sessionId)}/hangup");
            headersApplier.Apply(request, _openAi);
            using var timeout = new CancellationTokenSource(AttachTimeout);
            using var response = await CreateClient().SendAsync(request, timeout.Token);
            logger.LogInformation("Requested voice session hangup. Status={Status}", (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning("Voice session hangup failed. Reason={Reason}", ex.Message);
        }
    }

    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = OpenAiBaseUrl.ResolveBaseAddress(_openAi.BaseUrl);
        return client;
    }

    private Uri BuildAttachUri(string sessionId)
    {
        var uri = new UriBuilder(new Uri(
            OpenAiBaseUrl.ResolveBaseAddress(_openAi.BaseUrl), $"live/sessions/{Uri.EscapeDataString(sessionId)}/attach"));
        uri.Scheme = uri.Scheme == Uri.UriSchemeHttp ? Uri.UriSchemeWs : Uri.UriSchemeWss;
        return uri.Uri;
    }

    private void ApplyHeaders(ClientWebSocket socket)
    {
        using var source = new HttpRequestMessage();
        headersApplier.Apply(source, _openAi);
        source.Headers.Accept.Clear();
        foreach (var header in source.Headers)
        {
            socket.Options.SetRequestHeader(header.Key, string.Join(",", header.Value));
        }
    }

    /// <summary>Only the type and code are logged; provider messages can quote part of the key.</summary>
    private static async Task<(string? Type, string? Code)> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var error = body.RootElement.GetProperty("error");
            return (error.GetProperty("type").ToString(), error.TryGetProperty("code", out var code) ? code.ToString() : null);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return (null, null);
        }
    }
}
