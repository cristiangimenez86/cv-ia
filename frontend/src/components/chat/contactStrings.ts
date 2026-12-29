/** Contact form texts. They must not promise a date or a reply. */

import type { ContactFailure } from "@/lib/contact/contactClient";

export type ContactStrings = {
  open: string;
  title: string;
  invite: string;
  start: string;
  name: string;
  email: string;
  company: string;
  role: string;
  message: string;
  messageHint: string;
  shareConversation: string;
  privacy: string;
  send: string;
  sending: string;
  dismiss: string;
  sent: string;
  failures: Record<ContactFailure, string>;
};

const STRINGS: Record<"es" | "en", ContactStrings> = {
  es: {
    open: "Coordinar entrevista",
    title: "Coordinar una entrevista",
    invite: "¿Querés que sigamos en una entrevista? Dejame tus datos y me llegan por email.",
    start: "Dejar mis datos",
    name: "Nombre",
    email: "Email",
    company: "Empresa (opcional)",
    role: "Puesto (opcional)",
    message: "Mensaje (opcional)",
    messageHint: "Contame del puesto o cuándo podrías hablar",
    shareConversation: "Incluir esta conversación",
    privacy: "Tus datos y la conversación, si la incluís, se guardan y me llegan por email. Los uso solo para contactarte.",
    send: "Enviar",
    sending: "Enviando…",
    dismiss: "Cerrar formulario",
    sent: "¡Gracias! Ya recibí tus datos.",
    failures: {
      invalid: "Revisá el nombre y el email.",
      limit: "Por hoy no puedo recibir más formularios. Escribime a",
      unavailable: "No se pudo enviar. Probá de nuevo o escribime a",
    },
  },
  en: {
    open: "Arrange interview",
    title: "Arrange an interview",
    invite: "Would you like to continue in an interview? Leave your details and I'll get them by email.",
    start: "Leave my details",
    name: "Name",
    email: "Email",
    company: "Company (optional)",
    role: "Role (optional)",
    message: "Message (optional)",
    messageHint: "Tell me about the role or when you could talk",
    shareConversation: "Include this conversation",
    privacy: "Your details and the conversation, if you include it, are stored and sent to me by email. I only use them to contact you.",
    send: "Send",
    sending: "Sending…",
    dismiss: "Close form",
    sent: "Thanks! I've got your details.",
    failures: {
      invalid: "Check the name and the email address.",
      limit: "I can't take more forms today. Write to me at",
      unavailable: "It couldn't be sent. Try again or write to me at",
    },
  },
};

export function getContactStrings(locale: string): ContactStrings {
  return locale === "es" ? STRINGS.es : STRINGS.en;
}
