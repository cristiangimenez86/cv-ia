"use client";

import { useLayoutEffect, useRef, type KeyboardEvent, type RefObject } from "react";
import { AudioLines, Send } from "lucide-react";

type ChatInputProps = {
  value: string;
  onChange: (value: string) => void;
  onSend: () => void;
  disabled?: boolean;
  placeholder?: string;
  inputRef?: RefObject<HTMLTextAreaElement | null>;
  /** Shows the voice call button when set. */
  onVoice?: () => void;
  voiceLabel?: string;
};

/**
 * Chat input bar: textarea + send button.
 * Enter sends; Shift+Enter inserts newline.
 */
export function ChatInput({
  value,
  onChange,
  onSend,
  disabled,
  placeholder,
  inputRef,
  onVoice,
  voiceLabel,
}: ChatInputProps) {
  const fallbackRef = useRef<HTMLTextAreaElement>(null);
  const textareaRef = inputRef ?? fallbackRef;

  useLayoutEffect(() => {
    const textarea = textareaRef.current;
    if (!textarea) return;
    textarea.style.height = "auto";
    textarea.style.height = `${Math.min(textarea.scrollHeight, 216)}px`;
    textarea.style.overflowY = textarea.scrollHeight > 216 ? "auto" : "hidden";
  }, [value, textareaRef]);

  const handleKeyDown = (e: KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing) {
      e.preventDefault();
      if (value.trim() && !disabled) onSend();
    }
  };

  return (
    <div className="flex items-center gap-3 px-3 py-3 border-t border-border">
      <textarea
        ref={textareaRef}
        value={value}
        onChange={(e) => onChange(e.target.value)}
        onKeyDown={handleKeyDown}
        aria-label={placeholder}
        placeholder={placeholder}
        disabled={disabled}
        rows={3}
        className="cv-chat-textarea flex-1 resize-none rounded-lg border border-border bg-surface-2 px-3 py-2.5 text-sm text-foreground placeholder:text-muted focus:outline-none disabled:opacity-50"
      />
      <div className="cv-chat-input-actions flex shrink-0 flex-col gap-2">
        {onVoice && (
          <button
            type="button"
            onClick={onVoice}
            disabled={disabled}
            aria-label={voiceLabel}
            title={voiceLabel}
            className="cv-chat-send inline-flex h-10 w-10 items-center justify-center disabled:cursor-not-allowed"
          >
            <AudioLines className="h-4 w-4" />
          </button>
        )}
        <button
          onClick={onSend}
          disabled={disabled || !value.trim()}
          aria-label="Send"
          className="cv-chat-send inline-flex h-10 w-10 items-center justify-center disabled:cursor-not-allowed"
        >
          <Send className="h-4 w-4" />
        </button>
      </div>
    </div>
  );
}
