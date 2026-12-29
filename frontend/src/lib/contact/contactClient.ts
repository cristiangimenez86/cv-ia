import type { ChatMessage } from "@/components/chat/types";

/** Same-origin client for `/api/v1/interview-contacts`. */

const ENDPOINT = "/api/v1/interview-contacts";
// Below the API's limits of 40 messages and 20,000 characters.
const MAX_CONVERSATION_MESSAGES = 40;
const MAX_CONVERSATION_CHARS = 18_000;

export type ContactDetails = {
  name: string;
  email: string;
  company: string;
  role: string;
  message: string;
  website: string;
};

export type ContactFailure = "invalid" | "limit" | "unavailable";

type ConversationMessage = Pick<ChatMessage, "role" | "content" | "localOnly">;

export async function isContactAvailable(signal?: AbortSignal): Promise<boolean> {
  try {
    const response = await fetch(ENDPOINT, { signal, cache: "no-store" });
    if (!response.ok) return false;
    return ((await response.json()) as { available?: unknown }).available === true;
  } catch {
    return false;
  }
}

/** The most recent messages, without the page's own notices. */
export function conversationToShare(messages: readonly ConversationMessage[]) {
  const shared: { role: ChatMessage["role"]; content: string }[] = [];
  let remaining = MAX_CONVERSATION_CHARS;
  for (const { role, content, localOnly } of [...messages].reverse()) {
    if (localOnly || !content.trim()) continue;
    if (shared.length === MAX_CONVERSATION_MESSAGES || content.length > remaining) break;
    shared.push({ role, content });
    remaining -= content.length;
  }
  return shared.reverse();
}

/** Returns null once the details are stored. */
export async function sendContact(
  lang: string,
  details: ContactDetails,
  conversation?: ReturnType<typeof conversationToShare>,
): Promise<ContactFailure | null> {
  try {
    const response = await fetch(ENDPOINT, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ lang, ...details, conversation }),
    });
    if (response.ok) return null;
    if (response.status === 400) return "invalid";
    // The API also answers 429 for a burst of requests, which has no code.
    const body = (await response.json().catch(() => ({}))) as { code?: unknown };
    return body.code === "contact_limit" ? "limit" : "unavailable";
  } catch {
    return "unavailable";
  }
}
