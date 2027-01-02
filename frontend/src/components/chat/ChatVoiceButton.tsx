import { AudioLines } from "lucide-react";

type ChatVoiceButtonProps = {
  onClick: () => void;
  label: string;
  disabled?: boolean;
  inlineLabel?: string;
};

export function ChatVoiceButton({ onClick, label, disabled, inlineLabel }: ChatVoiceButtonProps) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      aria-label={label}
      title={inlineLabel ? undefined : label}
      className={inlineLabel
        ? "inline-flex min-h-6 items-center gap-1 rounded-sm align-baseline font-semibold text-primary underline underline-offset-2 disabled:opacity-60"
        : "cv-chat-send inline-flex min-h-10 w-10 items-center justify-center disabled:cursor-not-allowed"}
    >
      {inlineLabel}
      <AudioLines className="h-4 w-4 shrink-0" aria-hidden />
    </button>
  );
}
