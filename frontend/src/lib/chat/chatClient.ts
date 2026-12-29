import type { ChatMessage } from "@/components/chat/types";

/**
 * Browser-side client for `POST /api/v1/chat/completions`.
 *
 * - Returns a discriminated `ChatResult` instead of throwing, so the UI does
 *   not have to wrap calls in `try/catch` just to render expected 4xx/5xx
 *   responses (and the Next dev overlay does not flash on them).
 * - Retries 429 a couple of times honoring `Retry-After`.
 */

export type ChatResult =
  | { ok: true; content: string; suggestsContact: boolean }
  | { ok: false; status: number; apiMessage?: string; apiCode?: string };

const MAX_429_RETRIES = 2;
const RETRY_AFTER_CAP_MS = 60_000;
// Match the API's default history budget and keep even escaped JSON within the request-size limit.
const MAX_MESSAGES = 20;
const MAX_HISTORY_CHARS = 8_000;
const MAX_MESSAGE_CHARS = 4_000;

type ConversationMessage = Pick<ChatMessage, "role" | "content" | "localOnly">;

function recentConversation(userText: string, history: readonly ConversationMessage[]) {
  const recent = history.filter(({ localOnly }) => !localOnly).slice(-(MAX_MESSAGES - 1));
  recent.push({ role: "user", content: userText });

  let remaining = MAX_HISTORY_CHARS;
  const messages: { role: ChatMessage["role"]; content: string }[] = [];
  for (const { role, content } of recent.reverse()) {
    if (remaining === 0) break;
    const bounded = content.trim().slice(0, Math.min(remaining, MAX_MESSAGE_CHARS))
      .replace(/[\uD800-\uDBFF]$/, "");
    if (!bounded) continue;
    messages.push({ role, content: bounded });
    remaining -= bounded.length;
  }
  return messages.reverse();
}

function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

/** Parses a `Retry-After` header in seconds. Returns null when missing/invalid. */
function retryAfterMs(response: Response): number | null {
  const raw = response.headers.get("retry-after");
  if (!raw) return null;
  const seconds = Number.parseInt(raw, 10);
  if (!Number.isFinite(seconds) || seconds < 0) return null;
  return seconds * 1000;
}

function parseApiErrorBody(text: string): { message?: string; code?: string } {
  try {
    const j = JSON.parse(text) as Record<string, unknown>;
    const message = j.message ?? j.Message ?? j.detail;
    const code = j.code ?? j.Code ?? j.error;
    return {
      message: typeof message === "string" ? message : undefined,
      code: typeof code === "string" ? code : undefined,
    };
  } catch {
    return {};
  }
}

/** Sends the new question and recent conversation to the chat completions endpoint. */
export async function requestChatCompletion(
  userText: string,
  locale: string,
  history: readonly ConversationMessage[] = [],
): Promise<ChatResult> {
  const url = "/api/v1/chat/completions";
  const body = JSON.stringify({
    lang: locale,
    messages: recentConversation(userText, history),
  });
  const headers = { "Content-Type": "application/json" };

  for (let attempt = 0; ; attempt += 1) {
    let response: Response;
    try {
      response = await fetch(url, { method: "POST", headers, body });
    } catch {
      return { ok: false, status: 0 };
    }

    if (response.ok) {
      try {
        const payload = (await response.json()) as { message?: { content?: string }; suggestsContact?: unknown };
        const content = payload.message?.content?.trim() || "No response content.";
        return { ok: true, content, suggestsContact: payload.suggestsContact === true };
      } catch {
        return { ok: false, status: 502 };
      }
    }

    if (response.status === 429 && attempt < MAX_429_RETRIES) {
      const delay = retryAfterMs(response) ?? 1500 * (attempt + 1);
      if (delay <= RETRY_AFTER_CAP_MS) {
        await sleep(delay);
        continue;
      }
    }

    const errText = await response.text();
    const { message: apiMessage, code: apiCode } = parseApiErrorBody(errText);
    return { ok: false, status: response.status, apiMessage, apiCode };
  }
}
