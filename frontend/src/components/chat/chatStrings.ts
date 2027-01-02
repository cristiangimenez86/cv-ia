/**
 * Bilingual UI strings + suggestion chips for the chat panel.
 * Lives next to the chat components so translators only touch this file.
 */

import type { ChatChip } from "./types";

type Locale = "es" | "en";

type ChatPanelStrings = {
  chips: ChatChip[];
  suggestionsTitle: string;
  greeting: string;
  voiceInvitation: { before: string; action: string; after: string };
  placeholder: string;
  headerTitle: string;
  closeAria: string;
};

const STRINGS: Record<Locale, ChatPanelStrings> = {
  es: {
    greeting: "¡Hola! Soy la **versión digital de Cristian**. Pregúntame por mi experiencia y mis proyectos como si estuviéramos en una entrevista.",
    voiceInvitation: { before: "Puedes escribir o ", action: "hablar por voz", after: " si lo prefieres." },
    suggestionsTitle: "Preguntas sugeridas",
    chips: [
      { label: "¿Qué sistemas de pago has desarrollado?", value: "¿Qué sistemas de pago has desarrollado?" },
      { label: "¿Cómo usas la IA al programar?", value: "¿Cómo usas la IA al programar?" },
      { label: "¿Qué buscas en tu próximo trabajo?", value: "¿Qué buscas en tu próximo trabajo?" },
    ],
    placeholder: "Escribe tu pregunta…",
    headerTitle: "Cristian · IA",
    closeAria: "Cerrar chat",
  },
  en: {
    greeting: "Hi! I’m **Cristian’s digital version**. Ask me about my experience and projects just as you would in an interview.",
    voiceInvitation: { before: "You can type or ", action: "talk by voice", after: " if you prefer." },
    suggestionsTitle: "Suggested questions",
    chips: [
      { label: "What payment systems have you built?", value: "What payment systems have you built?" },
      { label: "How do you use AI when coding?", value: "How do you use AI when coding?" },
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
