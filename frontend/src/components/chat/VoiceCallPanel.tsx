"use client";

import { useEffect, useRef, useState } from "react";
import { Mic, MicOff, Phone, PhoneOff, X } from "lucide-react";
import type { VoicePhase } from "./useVoiceCall";
import type { VoiceStrings } from "./voiceStrings";

type VoiceCallPanelProps = {
  phase: Exclude<VoicePhase, "idle">;
  muted: boolean;
  remainingSeconds: number;
  strings: VoiceStrings;
  readLevels: () => { visitor: number; assistant: number };
  onStart: () => void;
  onHangUp: () => void;
  onToggleMute: () => void;
};

/** Replaces the text input during a call. The transcript stays in the message list above. */
export function VoiceCallPanel({
  phase,
  muted,
  remainingSeconds,
  strings,
  readLevels,
  onStart,
  onHangUp,
  onToggleMute,
}: VoiceCallPanelProps) {
  const primaryRef = useRef<HTMLButtonElement>(null);
  const { sphereRef, assistantSpeaking } = useSphere(phase === "live", readLevels);

  useEffect(() => {
    primaryRef.current?.focus();
  }, [phase]);

  const status = phase === "notice" ? strings.title
    : phase === "connecting" ? strings.connecting
    : assistantSpeaking ? strings.speaking
    : muted ? strings.muted
    : strings.listening;

  return (
    <section aria-label={strings.title} className="cv-voice shrink-0 border-t border-border px-4 py-4">
      <div ref={sphereRef} className="cv-voice-sphere" data-phase={phase} data-muted={muted} aria-hidden />
      <p role="status" className="text-sm font-semibold text-foreground">{status}</p>

      {phase === "notice" ? (
        <>
          <p className="max-w-sm text-center text-xs leading-relaxed text-muted">{strings.notice}</p>
          <div className="flex gap-2">
            <button type="button" onClick={onHangUp} className="cv-voice-button">
              <X className="h-4 w-4" aria-hidden />
              {strings.cancel}
            </button>
            <button ref={primaryRef} type="button" onClick={onStart} className="cv-voice-button" data-variant="primary">
              <Phone className="h-4 w-4" aria-hidden />
              {strings.start}
            </button>
          </div>
        </>
      ) : (
        <>
          {phase === "live" && (
            <p className="text-xs tabular-nums text-muted">
              {strings.remaining} {formatTime(remainingSeconds)}
            </p>
          )}
          <div className="flex gap-2">
            {phase === "live" && (
              <button type="button" onClick={onToggleMute} aria-pressed={muted} className="cv-voice-button">
                {muted ? <MicOff className="h-4 w-4" aria-hidden /> : <Mic className="h-4 w-4" aria-hidden />}
                {muted ? strings.unmute : strings.mute}
              </button>
            )}
            <button ref={primaryRef} type="button" onClick={onHangUp} className="cv-voice-button" data-variant="danger">
              <PhoneOff className="h-4 w-4" aria-hidden />
              {strings.hangUp}
            </button>
          </div>
        </>
      )}
    </section>
  );
}

function formatTime(seconds: number) {
  return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")}`;
}

const SPEAKING_LEVEL = 0.06;
const SPEAKING_HOLD_MS = 600;

/** Moves the sphere with the voices without rendering on every frame. */
function useSphere(active: boolean, readLevels: () => { visitor: number; assistant: number }) {
  const sphereRef = useRef<HTMLDivElement>(null);
  const [assistantSpeaking, setAssistantSpeaking] = useState(false);

  useEffect(() => {
    if (!active) return;
    const still = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const sphere = sphereRef.current;
    let frame = 0;
    let smooth = 0;
    let lastSpoke = -Infinity;
    const draw = (now: number) => {
      const { visitor, assistant } = readLevels();
      if (assistant > SPEAKING_LEVEL) lastSpoke = now;
      setAssistantSpeaking(now - lastSpoke < SPEAKING_HOLD_MS);
      smooth += (Math.max(assistant, visitor * 0.6) - smooth) * 0.25;
      if (!still) sphere?.style.setProperty("--voice-level", smooth.toFixed(3));
      frame = requestAnimationFrame(draw);
    };
    frame = requestAnimationFrame(draw);
    return () => {
      cancelAnimationFrame(frame);
      sphere?.style.removeProperty("--voice-level");
      setAssistantSpeaking(false);
    };
  }, [active, readLevels]);

  return { sphereRef, assistantSpeaking };
}
