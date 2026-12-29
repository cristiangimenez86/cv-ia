import test from "node:test";
import assert from "node:assert/strict";
import { appendTranscript, parseTranscriptEvent } from "../src/lib/voice/transcript.ts";

function conversation(deltas, initial = [], callId = "call-1") {
  let id = 0;
  return deltas.reduce(
    (messages, [role, text, startMs, endMs]) =>
      appendTranscript(messages, { role, text, startMs, endMs }, callId, () => `${callId}-${id++}`),
    initial,
  );
}

const summary = (messages) => messages.map(({ role, content }) => [role, content]);

test("reads only transcript events", () => {
  const event = { type: "session.input_transcript.delta", delta: "Hola", start_ms: 10, end_ms: 40 };
  assert.deepEqual(parseTranscriptEvent(JSON.stringify(event)), { role: "user", text: "Hola", startMs: 10, endMs: 40 });
  assert.equal(parseTranscriptEvent(JSON.stringify({ ...event, type: "session.output_transcript.delta" })).role, "assistant");
  assert.equal(parseTranscriptEvent(JSON.stringify({ type: "error", error: {} })), null);
  assert.equal(parseTranscriptEvent("not json"), null);
  assert.equal(parseTranscriptEvent("null"), null);
  assert.equal(parseTranscriptEvent(new ArrayBuffer(2)), null);
});

test("joins the deltas of a turn exactly as they arrive", () => {
  assert.deepEqual(summary(conversation([
    ["assistant", " Hola,", 0, 300],
    ["assistant", " soy la versión", 300, 700],
    ["user", "¿Qué hacés", 2000, 2500],
    ["user", " hoy?", 2500, 2700],
  ])), [["assistant", "Hola, soy la versión"], ["user", "¿Qué hacés hoy?"]]);
});

test("a short overlap does not split a sentence, but a new turn starts its own bubble", () => {
  assert.deepEqual(summary(conversation([
    ["user", "Contame de", 0, 900],
    ["assistant", "Ajá", 800, 1000],
    ["user", " Travelport", 1000, 1500],
    ["assistant", "Lideré un sistema", 4000, 5000],
    ["user", "¿Y después?", 9000, 9500],
  ])), [
    ["user", "Contame de Travelport"],
    ["assistant", "Ajá Lideré un sistema"],
    ["user", "¿Y después?"],
  ]);
});

test("a new call never continues a previous one or a typed message", () => {
  const first = conversation([["assistant", "Chau", 0, 500]], [{ id: "a", role: "assistant", content: "Hola" }]);
  const second = conversation([["assistant", "Hola de nuevo", 0, 500]], first, "call-2");
  assert.deepEqual(summary(second), [["assistant", "Hola"], ["assistant", "Chau"], ["assistant", "Hola de nuevo"]]);
});
