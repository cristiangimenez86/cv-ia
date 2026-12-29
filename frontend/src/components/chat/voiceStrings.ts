/** Voice call texts. Like the chat errors, they never mention providers, keys or billing. */

import type { VoiceOutcome } from "./useVoiceCall";

export type VoiceStrings = {
  open: string;
  title: string;
  notice: string;
  start: string;
  cancel: string;
  connecting: string;
  listening: string;
  speaking: string;
  muted: string;
  mute: string;
  unmute: string;
  hangUp: string;
  remaining: string;
  outcomes: Record<VoiceOutcome, string>;
};

const STRINGS: Record<"es" | "en", VoiceStrings> = {
  es: {
    open: "Hablar por voz",
    title: "Llamada con la versión digital de Cristian",
    notice: "Vas a hablar con una IA que usa una voz sintética, no la de Cristian. La llamada usa tu micrófono y envía el audio a un servicio externo de IA para poder responderte. Este sitio no guarda el audio.",
    start: "Empezar",
    cancel: "Volver",
    connecting: "Conectando…",
    listening: "Te escucho",
    speaking: "Hablando",
    muted: "Micrófono silenciado",
    mute: "Silenciar",
    unmute: "Activar micrófono",
    hangUp: "Cortar",
    remaining: "Quedan",
    outcomes: {
      time_limit: "La llamada llegó a su límite de tiempo. Podemos seguir por acá.",
      disconnected: "Se cortó la llamada. Podés volver a llamar o seguir por acá.",
      microphone_denied: "No tengo permiso para usar el micrófono. Habilitalo en el navegador para este sitio o seguí por acá.",
      microphone_missing: "No encontré un micrófono disponible. Revisá que esté conectado y que otra aplicación no lo esté usando.",
      visitor_limit: "Ya usaste tu tiempo de llamadas de hoy. Podés volver mañana o seguir por acá.",
      daily_limit: "Por hoy se terminó el tiempo de llamadas. Podés volver mañana o seguir por acá.",
      busy: "Hay otras llamadas en curso. Probá de nuevo en un rato o seguí por acá.",
      offline: "No pude conectarme. Revisá tu conexión y probá de nuevo.",
      unavailable: "Las llamadas no están disponibles en este momento. Podemos seguir por acá.",
    },
  },
  en: {
    open: "Talk by voice",
    title: "Call with Cristian's digital version",
    notice: "You'll be talking to an AI with a synthetic voice, not Cristian's own. The call uses your microphone and sends the audio to an external AI service so it can answer you. This site doesn't store the audio.",
    start: "Start",
    cancel: "Back",
    connecting: "Connecting…",
    listening: "Listening",
    speaking: "Speaking",
    muted: "Microphone muted",
    mute: "Mute",
    unmute: "Unmute",
    hangUp: "Hang up",
    remaining: "Time left",
    outcomes: {
      time_limit: "The call reached its time limit. We can keep going here.",
      disconnected: "The call dropped. You can call again or keep going here.",
      microphone_denied: "I don't have permission to use the microphone. Allow it for this site in your browser, or keep going here.",
      microphone_missing: "I couldn't find a microphone. Check that it's connected and not in use by another app.",
      visitor_limit: "You've used your call time for today. You can come back tomorrow or keep going here.",
      daily_limit: "Call time is used up for today. You can come back tomorrow or keep going here.",
      busy: "There are other calls in progress. Try again in a while, or keep going here.",
      offline: "I couldn't connect. Check your connection and try again.",
      unavailable: "Calls aren't available right now. We can keep going here.",
    },
  },
};

export function getVoiceStrings(locale: string): VoiceStrings {
  return locale === "es" ? STRINGS.es : STRINGS.en;
}
