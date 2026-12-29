/** Same-origin client for `/api/v1/voice/sessions`. */

const ENDPOINT = "/api/v1/voice/sessions";

export type VoiceFailure =
  | "microphone_denied"
  | "microphone_missing"
  | "visitor_limit"
  | "daily_limit"
  | "busy"
  | "offline"
  | "unavailable";

export class VoiceError extends Error {
  readonly failure: VoiceFailure;

  constructor(failure: VoiceFailure) {
    super(failure);
    this.failure = failure;
  }
}

export async function isVoiceAvailable(signal?: AbortSignal): Promise<boolean> {
  try {
    const response = await fetch(ENDPOINT, { signal, cache: "no-store" });
    if (!response.ok) return false;
    return ((await response.json()) as { available?: unknown }).available === true;
  } catch {
    return false;
  }
}

export async function createVoiceSession(
  sdp: string,
  lang: string,
  signal: AbortSignal,
): Promise<{ sdp: string; maxSeconds: number }> {
  let response: Response;
  try {
    response = await fetch(ENDPOINT, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ lang, sdp }),
      signal,
    });
  } catch (error) {
    if (signal.aborted) throw error;
    throw new VoiceError("offline");
  }

  const body = (await response.json().catch(() => ({}))) as { sdp?: unknown; maxSeconds?: unknown; code?: unknown };
  if (response.status === 429) {
    throw new VoiceError(body.code === "voice_visitor_limit" ? "visitor_limit"
      : body.code === "voice_daily_limit" ? "daily_limit"
      : "busy");
  }
  if (!response.ok || typeof body.sdp !== "string" || typeof body.maxSeconds !== "number") {
    throw new VoiceError("unavailable");
  }
  return { sdp: body.sdp, maxSeconds: body.maxSeconds };
}
