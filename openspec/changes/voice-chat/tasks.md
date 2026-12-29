## 1. Backend

- [x] 1.1 Add `VoiceChatOptions`.
- [x] 1.2 Extract the shared grounding rules without changing the text chat prompt.
- [x] 1.3 Build the voice instructions from the CV and interview answers, with a size check.
- [x] 1.4 Create sessions with restricted browser permissions and return the SDP answer only after attaching.
- [x] 1.5 Supervise calls: time limit, inactivity, delegation, reattachment and final usage.
- [x] 1.6 Add `VoiceCapacity` with the daily allowance, concurrency and migration.
- [x] 1.7 Add `VoiceController`.
- [x] 1.8 Test limits, session configuration, supervision and errors against a fake provider.

## 2. Frontend

- [x] 2.1 Allow the microphone for `self` and proxy the voice routes.
- [x] 2.2 Add the WebRTC client and transcript grouping, with tests.
- [x] 2.3 Add the call button, notice, sphere, timer, mute and hang-up controls in both languages.

## 3. Verification

- [x] 3.1 Run `npm run lint`, `npm run test` and `npm run build`.
- [x] 3.2 Run a full browser call against a local fake provider.
- [x] 3.3 Document local setup and limits in `docs/local-integration.md` and the endpoints in `docs/api/api-spec.yml`.
- [x] 3.4 Make a live call, confirm the attach order, compare voices and record the measured cost.
- [x] 3.5 Limit the daily time per visitor.
- [x] 3.6 Confirm in production that Nginx resolves real visitor addresses.
- [x] 3.7 Use the loudspeaker on Android phones.
- [x] 3.8 Confirm the loudspeaker and its volume on a real Android phone.
- [x] 3.9 Use a native voice on the English site.
- [ ] 3.10 Confirm a call in Safari on a real iPhone.
