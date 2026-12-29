## Why

Visitors can only type to Cristian's digital version. A spoken conversation is closer to a first interview call and shows the product better. It must not weaken the grounding rules, expose the API key or create open-ended spend.

## What Changes

- **frontend**: a call button next to the chat input starts a voice call. The panel shows an animated sphere, the live transcript of both sides, the remaining time, and mute and hang-up controls.
- **frontend**: the microphone is allowed for the site itself only. Two same-origin routes are proxied to the API.
- **backend**: a voice endpoint exchanges the WebRTC offer, keeps the API key and session configuration on the server, supervises each call over a server connection and ends it on time.
- **backend**: limits of 15 minutes per visitor, in one or more calls, and 120 minutes in total per UTC day, enforced on the server.
- **backend**: voice instructions reuse the chat's grounding rules and add spoken-style, accent and AI-disclosure rules.
- Voice is available whenever the API has a provider key.

## Non-goals

- Cloning Cristian's voice.
- Recording calls or storing transcripts on the server.
- Video, telephone calls, or resuming a finished call.
- Changing how text chat answers.

## Capabilities

### New Capabilities

- `voice-chat`: spoken conversation with Cristian's digital version, including session creation, limits, grounding, privacy and call controls.

### Modified Capabilities

None. Text chat requirements are unchanged.

## Impact

- `backend/src/CvIa.Api`: `VoiceController`, `VoiceCapacity`, one migration.
- `backend/src/CvIa.Infrastructure`: voice session client, supervisor and prompt builder.
- `frontend/src/components/chat`, `frontend/src/lib/voice`, the API proxy route and `next.config.ts`.
- Cost: USD 0.05 per minute, so at most USD 0.15 per call and USD 6 per day at the default limits.
