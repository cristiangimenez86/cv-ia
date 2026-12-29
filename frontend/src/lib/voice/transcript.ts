import type { ChatMessage, MessageRole } from "@/components/chat/types";

export type TranscriptDelta = {
  role: MessageRole;
  text: string;
  startMs: number;
  endMs: number;
};

/** Shorter gaps are the same sentence, even if the other side said "yes" in between. */
const PAUSE_MS = 1_500;

/** Reads a transcript event from the call's data channel. Returns null for any other event. */
export function parseTranscriptEvent(raw: unknown): TranscriptDelta | null {
  if (typeof raw !== "string") return null;
  let event: Record<string, unknown> | null;
  try {
    event = JSON.parse(raw) as Record<string, unknown> | null;
  } catch {
    return null;
  }
  const role = event?.type === "session.input_transcript.delta" ? "user"
    : event?.type === "session.output_transcript.delta" ? "assistant"
    : null;
  if (!event || !role || typeof event.delta !== "string" || !event.delta) return null;
  const startMs = Number(event.start_ms) || 0;
  return { role, text: event.delta, startMs, endMs: Number(event.end_ms) || startMs };
}

/**
 * Adds a delta to the conversation. The provider does not mark where a turn ends and both sides can talk at once,
 * so a delta continues its speaker's last turn unless the other side has taken over.
 */
export function appendTranscript(
  messages: readonly ChatMessage[],
  delta: TranscriptDelta,
  callId: string,
  createId: () => string,
): ChatMessage[] {
  const last = messages.length - 1;
  const index = [last, last - 1].find((i) => {
    const message = messages[i];
    return message?.voice?.callId === callId && message.role === delta.role
      && (i === last || delta.startMs - message.voice.endMs < PAUSE_MS);
  });

  if (index === undefined) {
    const content = delta.text.trimStart();
    if (!content) return [...messages];
    return [...messages, {
      id: createId(),
      role: delta.role,
      content,
      createdAt: new Date(),
      voice: { callId, endMs: delta.endMs },
    }];
  }

  return messages.map((message, i) => {
    if (i !== index || !message.voice) return message;
    // Deltas carry their own spaces within a sentence, but not after a pause.
    const paused = delta.startMs - message.voice.endMs >= PAUSE_MS;
    const joiner = paused && !/\s$/.test(message.content) && !/^\s/.test(delta.text) ? " " : "";
    return { ...message, content: message.content + joiner + delta.text, voice: { callId, endMs: delta.endMs } };
  });
}
