import { AudioLines } from "lucide-react";

type ChatVoiceButtonProps = {
  onClick: () => void;
  label: string;
  disabled?: boolean;
  showLabel?: boolean;
};

export function ChatVoiceButton({ onClick, label, disabled, showLabel }: ChatVoiceButtonProps) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      aria-label={label}
      title={showLabel ? undefined : label}
      className={`cv-chat-send inline-flex min-h-10 items-center justify-center disabled:cursor-not-allowed ${
        showLabel ? "mt-2 gap-2 px-3 py-1.5 text-sm font-semibold" : "w-10"
      }`}
    >
      <AudioLines className="h-4 w-4 shrink-0" aria-hidden />
      {showLabel && label}
    </button>
  );
}
