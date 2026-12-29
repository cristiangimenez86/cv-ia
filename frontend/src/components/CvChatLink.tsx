"use client";

import { ArrowDownRight } from "lucide-react";

export function CvChatLink({ label = "Chat" }: { label?: string }) {
  return (
    <button
      type="button"
      className="cv-hero-link"
      aria-haspopup="dialog"
      aria-controls="cv-chat-panel"
      onClick={() => document.querySelector<HTMLButtonElement>(".cv-chat-trigger")?.click()}
    >
      {label} <ArrowDownRight size={17} strokeWidth={1.6} aria-hidden />
    </button>
  );
}
