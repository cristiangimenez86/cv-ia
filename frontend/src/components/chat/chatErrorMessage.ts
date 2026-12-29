/**
 * Maps a failed `ChatResult` to a message for the visitor in the active locale.
 *
 * Visitors are usually recruiters, so provider, configuration and billing details
 * never appear here. The backend logs keep them.
 */

import type { ChatResult } from "@/lib/chat/chatClient";

type Locale = "es" | "en";

const DAILY_LIMIT: Record<Locale, string> = {
  es: "Por hoy el chat llegó a su límite de mensajes. Podés volver mañana o escribirme desde la sección de contacto.",
  en: "The chat has reached its message limit for today. You can come back tomorrow or reach me through the contact section.",
};

const BUSY: Record<Locale, string> = {
  es: "Hay muchas consultas en este momento. Probá de nuevo en un minuto.",
  en: "There are a lot of questions right now. Please try again in a minute.",
};

const OFFLINE: Record<Locale, string> = {
  es: "No pude conectarme. Revisá tu conexión y probá de nuevo.",
  en: "I couldn't connect. Check your connection and try again.",
};

const UNAVAILABLE: Record<Locale, string> = {
  es: "El chat no está disponible en este momento. Probá más tarde o escribime desde la sección de contacto.",
  en: "The chat isn't available right now. Try again later or reach me through the contact section.",
};

/** Returns the message body for an `ok: false` chat result. */
export function formatChatError(
  result: Extract<ChatResult, { ok: false }>,
  locale: string,
): string {
  const lang: Locale = locale === "es" ? "es" : "en";
  if (result.apiCode === "chat_daily_limit") return DAILY_LIMIT[lang];
  if (result.status === 429) return BUSY[lang];
  if (result.status === 0) return OFFLINE[lang];
  return UNAVAILABLE[lang];
}
