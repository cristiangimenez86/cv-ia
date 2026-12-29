import type { ChatMessage } from "@/components/chat/types";

/** The word that the voice instructions tell the AI to use for the form. */
const FORM_MENTION = /\b(?:formulario|form)\b/i;

/** Shows the form at the end of the chat. There is only one: an existing form moves there and keeps what was typed. */
export function showContactForm(
  messages: readonly ChatMessage[],
  mode: NonNullable<ChatMessage["contactForm"]>,
  createId: () => string,
): ChatMessage[] {
  const existing = messages.find((message) => message.contactForm);
  const form: ChatMessage = existing
    ? { ...existing, contactForm: existing.contactForm === "open" ? "open" : mode }
    : { id: createId(), role: "assistant", content: "", createdAt: new Date(), localOnly: true, contactForm: mode };
  return [...messages.filter((message) => message !== existing), form];
}

/** Offers the form after a call in which the visitor spoke, already open if the AI mentioned it. */
export function offerContactAfterCall(messages: readonly ChatMessage[], createId: () => string): ChatMessage[] {
  const callId = messages.filter((message) => message.voice).at(-1)?.voice?.callId;
  const call = messages.filter((message) => callId && message.voice?.callId === callId);
  if (!call.some(({ role }) => role === "user")) return [...messages];
  const mentioned = call.some(({ role, content }) => role === "assistant" && FORM_MENTION.test(content));
  return showContactForm(messages, mentioned ? "open" : "invite", createId);
}
