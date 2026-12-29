using System.Diagnostics;
using System.Net.WebSockets;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Voice;

/// <summary>Watches one call from the server and ends it on time, whatever the browser does.</summary>
internal sealed class VoiceCallSupervisor(
    TimeSpan maxDuration,
    TimeSpan inactivityLimit,
    Func<Task<ClientWebSocket?>> reattach,
    Func<Task> hangUp,
    ILogger logger)
{
    private const int MaxReattachments = 5;
    private const int MaxEventBytes = 4 * 1024 * 1024;
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan CloseGrace = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan WrapUpNotice = TimeSpan.FromSeconds(20);

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly SemaphoreSlim _sending = new(1, 1);
    private TimeSpan _lastSpeech;
    private TimeSpan? _closeSentAt;
    private bool _wrapUpSent;
    private bool _closed;
    private double _reportedSeconds;
    private string _reason = "unknown";

    /// <summary>Returns the seconds to charge against the daily allowance.</summary>
    public async Task<int> RunAsync(ClientWebSocket socket, CancellationToken stopping)
    {
        try
        {
            ClientWebSocket? current = socket;
            for (var connection = 0; current is not null; connection++)
            {
                using (current)
                {
                    await WatchAsync(current, stopping);
                }

                if (_closed || _closeSentAt is not null || connection == MaxReattachments)
                {
                    break;
                }

                logger.LogWarning("Lost the server connection to a voice call. Reattaching.");
                current = await reattach();
            }

            if (!_closed)
            {
                await hangUp();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Voice call supervision failed.");
            await hangUp();
        }

        // Without a final report, charge the time that the server measured.
        var seconds = _closed && _reportedSeconds > 0 ? _reportedSeconds : _clock.Elapsed.TotalSeconds;
        var billed = Math.Max(LiveVoiceCallService.MinimumBilledSeconds, (int)Math.Ceiling(seconds));
        logger.LogInformation("Voice call ended. Reason={Reason} Confirmed={Confirmed} BilledSeconds={BilledSeconds}", _reason, _closed, billed);
        return billed;
    }

    private async Task WatchAsync(ClientWebSocket socket, CancellationToken stopping)
    {
        var receiving = ReceiveAsync(socket);
        while (await Task.WhenAny(receiving, Task.Delay(CheckInterval)) != receiving)
        {
            var elapsed = _clock.Elapsed;
            if (_closeSentAt is { } sentAt)
            {
                if (elapsed - sentAt > CloseGrace)
                {
                    socket.Abort();
                    break;
                }

                continue;
            }

            if (stopping.IsCancellationRequested || elapsed >= maxDuration || elapsed - _lastSpeech >= inactivityLimit)
            {
                if (await SendAsync(socket, new { type = "session.close" }))
                {
                    _closeSentAt = elapsed;
                }
                else
                {
                    socket.Abort();
                }
            }
            else if (!_wrapUpSent && maxDuration > WrapUpNotice * 2 && elapsed >= maxDuration - WrapUpNotice)
            {
                _wrapUpSent = true;
                await AppendContextAsync(socket, delegationId: null, "The call will end in about 20 seconds. Wrap up at the next natural pause.");
            }
        }

        await receiving;
    }

    private async Task ReceiveAsync(ClientWebSocket socket)
    {
        var buffer = new byte[32 * 1024];
        using var message = new MemoryStream();
        try
        {
            while (!_closed)
            {
                var part = await socket.ReceiveAsync(buffer.AsMemory(), CancellationToken.None);
                if (part.MessageType == WebSocketMessageType.Close || message.Length + part.Count > MaxEventBytes)
                {
                    return;
                }

                message.Write(buffer, 0, part.Count);
                if (part.EndOfMessage)
                {
                    await HandleAsync(socket, message.GetBuffer().AsMemory(0, (int)message.Length));
                    message.SetLength(0);
                }
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or JsonException)
        {
            // The caller decides whether to reattach.
        }
    }

    private async Task HandleAsync(ClientWebSocket socket, ReadOnlyMemory<byte> json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        switch (root.GetProperty("type").GetString())
        {
            case "session.input_transcript.delta" or "session.output_transcript.delta":
                _lastSpeech = _clock.Elapsed;
                break;
            case "session.usage.updated":
                ReadUsage(root);
                break;
            case "session.closed":
                ReadUsage(root);
                _reason = root.TryGetProperty("reason", out var reason) ? reason.GetString() ?? _reason : _reason;
                _closed = true;
                break;
            case "session.delegation.created":
                // Delegation cannot be turned off, and an unanswered one would leave the visitor waiting.
                await AppendContextAsync(
                    socket,
                    root.GetProperty("delegation").GetProperty("id").GetString(),
                    "There is no more information available. Answer now from your instructions, following the rules for when you do not have an answer.");
                break;
            case "error":
                var error = root.GetProperty("error");
                logger.LogWarning("Voice session error. Type={Type} Code={Code}",
                    error.TryGetProperty("type", out var type) ? type.ToString() : null,
                    error.TryGetProperty("code", out var code) ? code.ToString() : null);
                break;
        }
    }

    private void ReadUsage(JsonElement root)
    {
        if (root.TryGetProperty("usage", out var usage) && usage.TryGetProperty("seconds", out var seconds) && seconds.TryGetDouble(out var value))
        {
            _reportedSeconds = value;
        }
    }

    private Task<bool> AppendContextAsync(ClientWebSocket socket, string? delegationId, string content) =>
        SendAsync(socket, new
        {
            type = "session.thinking.append",
            event_id = Guid.NewGuid().ToString(),
            delegation_id = delegationId,
            content
        });

    private async Task<bool> SendAsync(ClientWebSocket socket, object payload)
    {
        await _sending.WaitAsync();
        try
        {
            using var timeout = new CancellationTokenSource(SendTimeout);
            await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(payload), WebSocketMessageType.Text, endOfMessage: true, timeout.Token);
            return true;
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            _sending.Release();
        }
    }
}
