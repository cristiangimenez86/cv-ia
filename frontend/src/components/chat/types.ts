/** Chat message roles. */
export type MessageRole = "user" | "assistant";

/** Single chat message. */
export interface ChatMessage {
  id: string;
  role: MessageRole;
  content: string;
  createdAt: Date;
  localOnly?: boolean;
  /** Set on transcribed speech: the call it belongs to and where it ends within that call. */
  voice?: { callId: string; endMs: number };
}

/** Suggestion chip shown before first message. */
export interface ChatChip {
  label: string;
  value: string;
}
