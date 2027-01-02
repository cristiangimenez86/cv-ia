/**
 * Bilingual UI strings + suggestion chips for the chat panel.
 * Lives next to the chat components so translators only touch this file.
 */

import type { ChatChip } from "./types";

type Locale = "es" | "en";

type ChatPanelStrings = {
  chips: ChatChip[];
  greeting: string;
  placeholder: string;
  headerTitle: string;
  closeAria: string;
};

const STRINGS: Record<Locale, ChatPanelStrings> = {
  es: {
    greeting: "¡Hola! Soy el asistente de IA de Cristian. Respondo a partir de su CV y de las respuestas que preparó para entrevistas.",
    chips: [
      { label: "¿Cómo desarrollás con IA?", value: "¿Cómo desarrollás con IA?" },
      { label: "¿Qué hiciste en pagos?", value: "¿Qué hiciste en pagos?" },
      { label: "¿Qué buscás en tu próximo rol?", value: "¿Qué buscás en tu próximo rol?" },
    ],
    placeholder: "Escribí tu pregunta…",
    headerTitle: "Cristian · IA",
    closeAria: "Cerrar chat",
  },
  en: {
    greeting: "Hi! I’m Cristian’s AI assistant. I use his CV and prepared interview answers to respond to your questions.",
    chips: [
      { label: "How do you develop with AI?", value: "How do you develop with AI?" },
      { label: "What have you built in payments?", value: "What have you built in payments?" },
      { label: "What are you looking for next?", value: "What are you looking for next?" },
    ],
    placeholder: "Type your question…",
    headerTitle: "Cristian · AI",
    closeAria: "Close chat",
  },
};

export function getChatPanelStrings(locale: string): ChatPanelStrings {
  return locale === "es" ? STRINGS.es : STRINGS.en;
}
