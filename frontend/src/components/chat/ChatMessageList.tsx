"use client";

import { useEffect, useRef, type ReactNode } from "react";
import { ArrowUpRight } from "lucide-react";
import { ChatAssistantMarkdown } from "./ChatAssistantMarkdown";
import type { ChatMessage, ChatChip } from "./types";

type ChatMessageListProps = {
  messages: ChatMessage[];
  greetingAction?: ReactNode;
  chips?: ChatChip[];
  suggestionsTitle: string;
  onChipClick?: (value: string) => void;
  isLoading?: boolean;
  mobileViewportHeight?: number;
  locale: string;
  onNavigate: () => void;
  renderContactForm: (message: ChatMessage) => ReactNode;
};

/**
 * Scrollable message list with user/assistant bubbles.
 * Shows suggestion chips below the initial greeting.
 */
export function ChatMessageList({
  messages,
  greetingAction,
  chips,
  suggestionsTitle,
  onChipClick,
  isLoading,
  mobileViewportHeight,
  locale,
  onNavigate,
  renderContactForm,
}: ChatMessageListProps) {
  const endRef = useRef<HTMLDivElement>(null);
  const listRef = useRef<HTMLDivElement>(null);
  const formRef = useRef<HTMLDivElement>(null);

  // A spoken turn grows after it is added; typed messages arrive complete.
  const latest = messages[messages.length - 1];
  const voiceLength = latest?.voice ? latest.content.length : 0;

  // On short screens show the beginning of the welcome message before the suggestions.
  const greetingOnly = messages.length === 1 && latest?.localOnly && !latest.contactForm;

  useEffect(() => {
    if (greetingOnly) return;
    const form = formRef.current;
    const list = listRef.current;
    if (form && list && latest?.contactForm && form.offsetHeight > list.clientHeight) {
      // A form taller than the list is read from its title down.
      form.scrollIntoView({ behavior: "smooth", block: "start" });
    } else {
      endRef.current?.scrollIntoView({ behavior: "smooth" });
    }
  }, [greetingOnly, messages.length, latest?.id, latest?.contactForm, voiceLength, isLoading]);

  useEffect(() => {
    if (mobileViewportHeight === undefined || greetingOnly) return;
    const frame = requestAnimationFrame(() => {
      const list = listRef.current;
      if (list) list.scrollTop = list.scrollHeight;
    });
    return () => cancelAnimationFrame(frame);
  }, [mobileViewportHeight, greetingOnly]);

  return (
    <div ref={listRef} className="flex-1 min-h-0 overflow-y-auto px-4 py-3 space-y-3">
      {/* Message bubbles */}
      {messages.map((msg) => msg.contactForm ? (
        <div key={msg.id} ref={formRef}>{renderContactForm(msg)}</div>
      ) : (
        <div
          key={msg.id}
          className={`flex ${msg.role === "user" ? "justify-end" : "justify-start"} ${greetingOnly ? "cv-chat-welcome" : ""}`}
        >
          <div
            className={`max-w-[85%] rounded-xl px-3.5 py-2.5 text-sm leading-relaxed ${
              msg.role === "user"
                ? "whitespace-pre-wrap bg-primary text-primary-foreground"
                : "border border-border bg-surface-2 text-foreground"
            }`}
          >
            {msg.role === "user" || msg.voice ? (
              msg.content
            ) : (
              <ChatAssistantMarkdown
                content={msg.content}
                locale={locale}
                onNavigate={onNavigate}
              />
            )}
            {greetingOnly && greetingAction}
          </div>
        </div>
      ))}

      {/* Suggestion chips — visible until the visitor sends a message */}
      {greetingOnly && chips && chips.length > 0 && (
        <div role="group" aria-label={suggestionsTitle} className="cv-chat-suggestions">
          <h4>{suggestionsTitle}</h4>
          {chips.map((chip) => (
            <button
              key={chip.value}
              type="button"
              disabled={isLoading}
              onClick={() => onChipClick?.(chip.value)}
              className="cv-chat-question"
            >
              {chip.label}
              <ArrowUpRight size={16} aria-hidden />
            </button>
          ))}
        </div>
      )}

      {/* Typing indicator */}
      {isLoading && (
        <div className="flex justify-start">
          <div className="bg-surface-2 text-muted border border-border rounded-xl px-4 py-2.5 text-sm flex gap-1">
            <span className="animate-bounce" style={{ animationDelay: "0ms" }}>
              ·
            </span>
            <span
              className="animate-bounce"
              style={{ animationDelay: "150ms" }}
            >
              ·
            </span>
            <span
              className="animate-bounce"
              style={{ animationDelay: "300ms" }}
            >
              ·
            </span>
          </div>
        </div>
      )}

      <div ref={endRef} />
    </div>
  );
}
