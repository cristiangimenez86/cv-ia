import test from "node:test";
import assert from "node:assert/strict";
import { createVoiceSession, isVoiceAvailable } from "../src/lib/voice/voiceSession.ts";

const reply = (t, response) => t.mock.method(globalThis, "fetch", async () => response());
const start = () => createVoiceSession("v=0", "es", new AbortController().signal);

test("sends the offer to the same origin and returns the answer", async (t) => {
  const fetch = reply(t, () => Response.json({ sdp: "answer", maxSeconds: 180 }));
  assert.deepEqual(await start(), { sdp: "answer", maxSeconds: 180 });
  const [url, options] = fetch.mock.calls[0].arguments;
  assert.equal(url, "/api/v1/voice/sessions");
  assert.deepEqual(JSON.parse(options.body), { lang: "es", sdp: "v=0" });
});

for (const [status, code, failure] of [
  [429, "voice_visitor_limit", "visitor_limit"],
  [429, "voice_daily_limit", "daily_limit"],
  [429, "voice_busy", "busy"],
  [503, "voice_unavailable", "unavailable"],
]) {
  test(`maps ${status} ${code} to ${failure}`, async (t) => {
    reply(t, () => Response.json({ code }, { status }));
    await assert.rejects(start(), { failure });
  });
}

test("network and malformed responses fail without details", async (t) => {
  const fetch = reply(t, () => { throw new TypeError("network"); });
  await assert.rejects(start(), { failure: "offline" });
  assert.equal(await isVoiceAvailable(), false);
  fetch.mock.mockImplementation(async () => new Response("<html>"));
  await assert.rejects(start(), { failure: "unavailable" });
  assert.equal(await isVoiceAvailable(), false);
});
