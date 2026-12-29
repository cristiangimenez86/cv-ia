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
    greeting: "¡Hola! Soy la versión digital de Cristian, una IA que responde a partir de mi CV y de lo que suelo contar en entrevistas. Preguntame lo que me preguntarías en una primera charla.",
    chips: [
      { label: "¿Cómo desarrollás con IA?", value: "¿Cómo desarrollás con IA?" },
      { label: "¿En qué proyectos trabajaste?", value: "¿En qué proyectos trabajaste?" },
      { label: "¿Qué buscás en tu próximo rol?", value: "¿Qué buscás en tu próximo rol?" },
    ],
    placeholder: "Escribí tu pregunta…",
    headerTitle: "Cristian, versión digital",
    closeAria: "Cerrar chat",
  },
  en: {
    greeting: "Hi! I'm Cristian's digital version, an AI that answers from my CV and what I usually share in interviews. Ask me whatever you'd ask in a first call.",
    chips: [
      { label: "How do you develop with AI?", value: "How do you develop with AI?" },
      { label: "Which projects have you worked on?", value: "Which projects have you worked on?" },
      { label: "What are you looking for next?", value: "What are you looking for next?" },
    ],
    placeholder: "Type your question…",
    headerTitle: "Cristian, digital version",
    closeAria: "Close chat",
  },
};

export function getChatPanelStrings(locale: string): ChatPanelStrings {
  return locale === "es" ? STRINGS.es : STRINGS.en;
}
