## Context

Text chat runs a scope model, RAG retrieval, an answer model and an output check for each message. A live voice model hears and speaks continuously, so none of those stages can sit between the visitor and the reply.

Facts checked in OpenAI's documentation on 2026-12-29:

| Topic | Finding | Source |
|---|---|---|
| Models | `gpt-live-1.2` (current) and `gpt-live-1.1`, through `POST /v1/live/sessions` | [create reference](https://developers.openai.com/api/reference/resources/live/methods/create) |
| Live price | USD 0.05 per active minute, billed per second. Creating a WebRTC session bills 15 seconds, credited to the call | [pricing](https://developers.openai.com/api/docs/pricing), [cost guide](https://developers.openai.com/api/docs/guides/voice-latency-cost?api=live) |
| Realtime mini price | `gpt-realtime-2.1-mini`: audio USD 10 in and USD 20 out per 1M tokens | [pricing](https://developers.openai.com/api/docs/pricing) |
| Duration | Connected calls last up to 2 hours and the request cannot lower it | create reference |
| Instructions | Up to 16,384 tokens | [session guide](https://developers.openai.com/api/docs/guides/live-conversations) |
| Browser permissions | `session.client.data_channel` lists the events the browser may send and receive | create reference |
| Argentine voices | `hornero` and `compas` (masculine), `calandria` (feminine) | session guide |
| Concurrency | No fixed limit published for GPT-Live | [rate limits](https://developers.openai.com/api/docs/guides/rate-limits) |

## Goals / Non-Goals

**Goals:** natural Rioplatense conversation, the same factual limits as text chat, bounded spend that a visitor cannot bypass, and no key or session configuration in the browser.

**Non-Goals:** production rollout, recordings, and a per-reply output filter for speech.

## Decisions

### 1. GPT-Live 1.2 instead of Realtime mini

It has standard Argentine voices and a flat price per minute, which makes the daily cap a real spending cap. Realtime mini can be cheaper, but its cost depends on tokens and accumulated context.

### 2. The full knowledge goes in the instructions; no RAG or delegate model

The CV and the interview answers total about 37,000 characters in the larger language, which fits in the instruction limit together with the rules. This removes retrieval latency and the cost of a second model. Live sessions are billed by time, so long instructions do not add cost. The builder rejects content above a character budget instead of truncating it silently.

GPT-Live has no documented way to turn delegation off. The instructions tell it not to delegate, and the server answers any delegation with a note that no more information is available.

### 3. The browser may only send `session.close`

By default the data channel accepts every client event, so a visitor could append instructions. The allow-list contains `session.close` only. The browser receives transcript deltas and errors. It does not receive `session.started` or `session.closed`, because those can carry the session configuration. Muting disables the local microphone track.

### 4. The server supervises before the browser gets the answer

1. The API reserves quota and creates the session.
2. It attaches the server WebSocket at `/v1/live/sessions/{id}/attach`.
3. Only then does it return the SDP answer.

If step 2 fails the browser never receives the answer, so an unsupervised call cannot start. The supervisor sends `session.close` at the time limit or after 60 seconds without any transcript. It reattaches if its connection drops. If it cannot, it calls the hangup endpoint, which is documented for SIP only and is therefore a last resort.

### 5. Quota is reserved in seconds

A call reserves up to 900 seconds, or what is left for the visitor or the day. It is rejected when less than 60 seconds are left, which would not fit a short exchange and the goodbye. When it ends, the unused part is returned, using the provider's reported usage when available and never less than the 15 seconds billed at creation. PostgreSQL holds the counter when RAG is enabled; otherwise it is in memory. If the API stops unexpectedly the reservation is kept, which errs towards spending less.

All calls together may use 7,200 seconds per day. Both daily limits were set by Cristian and are configurable.

Each visitor may use 900 seconds per day. The API only sees the web server's address, so Next.js forwards the one that Nginx resolved in `X-Visitor-Address`, for voice requests only. Without a valid address, visitors share one limit. Totals per visitor stay in memory: no address is stored or logged.

### 6. Transcripts use the existing message list

Each turn becomes a chat message, so the visitor can continue by text with context. Turns are grouped by speaker because the API does not mark turn ends. Assistant speech is rendered as plain text.

Each site language has its own voice: `hornero` in Spanish and `meridian`, North American, in English. The voice cannot change during a call, so a visitor who switches language keeps it.

### 7. Android phones

With echo cancellation, Chrome for Android uses the phone's own canceller and enters call mode: quiet sound, sometimes in the earpiece, with a separate volume. There is no other canceller to choose on Android. Without headphones, the call is opened without it and plays as media; the microphone closes while the assistant speaks, so visitors cannot interrupt by voice there. With headphones, call mode is kept and interruptions work.

iPhones need the opposite. WebKit sends the call to the loudspeaker while the microphone is open with echo cancellation, and [users report](https://bugs.webkit.org/show_bug.cgi?id=326286) the earpiece without it, so it stays on. The same report describes crackling on iOS 27.0 that is gone in 27.2.

### 8. Cristian's own voice is not used

Checked in the [custom voices guide](https://developers.openai.com/api/docs/guides/custom-voices) on 2026-12-29. Creating a voice from a recording needs access granted by OpenAI, and for GPT-Live the guide documents recorded voices on `gpt-live-1.1` with English accents only. Voices created from a text description are open to all customers, but they do not reproduce a real person's voice.

### 9. Disclosure

The first spoken sentence says that it is an AI version of Cristian. Before the call, the panel says that the microphone is used, that audio goes to an external AI service, and that this site does not store it. `store` is `false`.

## Risks / Trade-offs

- **No reply filter.** Speech is heard as it is generated, so a wrong statement cannot be withdrawn. → Shared grounding rules, no tools, no browser instructions. Test by ear before production.
- **One visitor can use the daily minutes.** → 15 minutes per visitor and day, plus two concurrent calls. People behind one address share it, and changing networks avoids it; the shared limit still bounds the cost.
- **API crash during a call.** The provider could keep the session open while the visitor stays connected. → The browser also ends the call on time. The remaining exposure is a modified client during a crash.
- **Accent.** The documentation says "Argentine", not Rioplatense. → `VoiceChat:Voice` is configurable, to compare `hornero` and `compas`.
- **Provider retention.** `store: false` disables recordings, not the provider's own abuse monitoring. → The notice says that this site does not store audio and makes no claim about the provider.

## Migration Plan

Voice is on whenever the API has a provider key; there is no flag, by Cristian's decision. The migration adds one table, which older versions ignore. To roll back, deploy the previous images.

## Open Questions

None.

## Live check, 2026-12-29

- The server connection attaches before the browser connects, and `session.close` ends the call with confirmed usage.
- Connecting took about 5 seconds with microphone access, and the greeting started about 1.4 seconds later.
- A 29-second call was reported as 29 seconds, which is about USD 0.024. A call without speech was charged the 15-second minimum.
- Cristian approved `hornero`.
