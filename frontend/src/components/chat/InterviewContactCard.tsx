"use client";

import { useId, useState, type FormEvent, type InputHTMLAttributes } from "react";
import { X } from "lucide-react";
import { conversationToShare, sendContact, type ContactFailure } from "@/lib/contact/contactClient";
import { getContactStrings } from "./contactStrings";
import type { ChatMessage } from "./types";

type InterviewContactCardProps = {
  mode: NonNullable<ChatMessage["contactForm"]>;
  locale: string;
  /** Shown when the form cannot be sent. */
  fallbackEmail: string;
  messages: readonly ChatMessage[];
  onOpen: () => void;
  onDismiss: () => void;
  onSent: () => void;
};

/** Lets the visitor leave their details. Only the visitor can send them. */
export function InterviewContactCard({
  mode,
  locale,
  fallbackEmail,
  messages,
  onOpen,
  onDismiss,
  onSent,
}: InterviewContactCardProps) {
  const strings = getContactStrings(locale);
  const titleId = useId();
  const [sending, setSending] = useState(false);
  const [failure, setFailure] = useState<ContactFailure | null>(null);
  const conversation = conversationToShare(messages);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (sending) return;
    const form = new FormData(event.currentTarget);
    const field = (name: string) => String(form.get(name) ?? "").trim();
    setSending(true);
    setFailure(null);
    const result = await sendContact(
      locale,
      {
        name: field("name"),
        email: field("email"),
        company: field("company"),
        role: field("role"),
        message: field("message"),
        website: field("website"),
      },
      form.has("conversation") ? conversation : undefined,
    );
    if (result === null) {
      onSent();
      return;
    }
    setFailure(result);
    setSending(false);
  }

  return (
    <section aria-labelledby={titleId} className="cv-chat-contact">
      <div className="flex items-start justify-between gap-2">
        <h4 id={titleId} className="text-sm font-semibold text-foreground">{strings.title}</h4>
        <button type="button" onClick={onDismiss} aria-label={strings.dismiss} className="cv-chat-contact-dismiss">
          <X className="h-4 w-4" aria-hidden />
        </button>
      </div>

      {mode === "invite" ? (
        <>
          <p className="text-sm leading-relaxed text-foreground">{strings.invite}</p>
          <button type="button" onClick={onOpen} className="cv-voice-button self-start" data-variant="primary">
            {strings.start}
          </button>
        </>
      ) : (
        <form onSubmit={submit} className="flex flex-col gap-2.5">
          <Field label={strings.name} name="name" autoComplete="name" maxLength={100} required />
          <Field label={strings.email} name="email" type="email" autoComplete="email" maxLength={254} required />
          <div className="grid grid-cols-2 gap-2.5">
            <Field label={strings.company} name="company" autoComplete="organization" maxLength={120} />
            <Field label={strings.role} name="role" maxLength={120} />
          </div>
          <label className="cv-chat-contact-field">
            {strings.message}
            <textarea name="message" rows={2} maxLength={2000} placeholder={strings.messageHint} />
          </label>
          {/* People never see this field. Only bots fill it in. */}
          <div className="cv-chat-contact-trap" aria-hidden="true">
            <input name="website" tabIndex={-1} autoComplete="off" />
          </div>
          {conversation.length > 0 && (
            <label className="flex items-center gap-2 text-xs text-foreground">
              <input type="checkbox" name="conversation" defaultChecked className="h-4 w-4" />
              {strings.shareConversation}
            </label>
          )}
          <p className="text-xs leading-relaxed text-muted">{strings.privacy}</p>
          {failure && (
            <p role="alert" className="text-xs leading-relaxed text-foreground">
              {strings.failures[failure]}
              {failure !== "invalid" && (
                <>
                  {" "}
                  <a href={`mailto:${fallbackEmail}`} className="font-semibold underline">{fallbackEmail}</a>.
                </>
              )}
            </p>
          )}
          <button type="submit" disabled={sending} className="cv-voice-button self-start disabled:opacity-60" data-variant="primary">
            {sending ? strings.sending : strings.send}
          </button>
        </form>
      )}
    </section>
  );
}

function Field({ label, ...input }: { label: string } & InputHTMLAttributes<HTMLInputElement>) {
  return (
    <label className="cv-chat-contact-field">
      {label}
      <input {...input} />
    </label>
  );
}
