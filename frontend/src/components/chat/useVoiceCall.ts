"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { startVoiceCall, supportsVoiceCalls, type VoiceCall } from "@/lib/voice/voiceCall";
import { appendTranscript } from "@/lib/voice/transcript";
import { isVoiceAvailable, VoiceError, type VoiceFailure } from "@/lib/voice/voiceSession";
import { createMessageId } from "./messageId";
import type { ChatMessage } from "./types";

export type VoicePhase = "idle" | "notice" | "connecting" | "live";
export type VoiceOutcome = VoiceFailure | "time_limit" | "disconnected";

/** The server ends the call slightly before or after the browser's own timer. */
const TIME_LIMIT_MARGIN_SECONDS = 3;

/** Runs one voice call at a time and writes both sides' transcript into the chat. */
export function useVoiceCall(
  locale: string,
  setMessages: React.Dispatch<React.SetStateAction<ChatMessage[]>>,
  onOutcome: (outcome: VoiceOutcome) => void,
) {
  const [available, setAvailable] = useState(false);
  const [phase, setPhase] = useState<VoicePhase>("idle");
  const [muted, setMuted] = useState(false);
  const [remainingSeconds, setRemainingSeconds] = useState(0);
  const callRef = useRef<VoiceCall | null>(null);
  const attemptRef = useRef<AbortController | null>(null);

  useEffect(() => {
    if (!supportsVoiceCalls()) return;
    const controller = new AbortController();
    void isVoiceAvailable(controller.signal).then((result) => {
      if (!controller.signal.aborted) setAvailable(result);
    });
    return () => controller.abort();
  }, []);

  const release = useCallback(() => {
    attemptRef.current?.abort();
    attemptRef.current = null;
    callRef.current?.hangUp();
    callRef.current = null;
  }, []);

  // Closing the chat ends the call.
  useEffect(() => release, [release]);

  const end = useCallback((outcome?: VoiceOutcome) => {
    release();
    setPhase("idle");
    if (outcome) onOutcome(outcome);
  }, [onOutcome, release]);

  // Timers and callbacks of a running call must not restart when the parent renders.
  const endRef = useRef(end);
  useEffect(() => {
    endRef.current = end;
  }, [end]);

  const start = useCallback(async () => {
    if (attemptRef.current) return;
    const attempt = new AbortController();
    attemptRef.current = attempt;
    const callId = createMessageId();
    setMuted(false);
    setPhase("connecting");
    let startedAt = 0;
    let maxSeconds = 0;
    try {
      const call = await startVoiceCall({
        lang: locale,
        signal: attempt.signal,
        onTranscript: (delta) =>
          setMessages((previous) => appendTranscript(previous, delta, callId, createMessageId)),
        onDisconnected: () => {
          const elapsed = (Date.now() - startedAt) / 1000;
          endRef.current(elapsed >= maxSeconds - TIME_LIMIT_MARGIN_SECONDS ? "time_limit" : "disconnected");
        },
      });
      if (attempt.signal.aborted) {
        call.hangUp();
        return;
      }
      startedAt = Date.now();
      maxSeconds = call.maxSeconds;
      callRef.current = call;
      setRemainingSeconds(maxSeconds);
      setPhase("live");
    } catch (error) {
      if (!attempt.signal.aborted) endRef.current(error instanceof VoiceError ? error.failure : "unavailable");
    }
  }, [locale, setMessages]);

  useEffect(() => {
    if (phase !== "live" || !callRef.current) return;
    const deadline = Date.now() + callRef.current.maxSeconds * 1000;
    const timer = setInterval(() => {
      const remaining = Math.max(0, Math.ceil((deadline - Date.now()) / 1000));
      setRemainingSeconds(remaining);
      if (remaining === 0) endRef.current("time_limit");
    }, 500);
    return () => clearInterval(timer);
  }, [phase]);

  return {
    available,
    phase,
    muted,
    remainingSeconds,
    open: useCallback(() => setPhase("notice"), []),
    start,
    hangUp: useCallback(() => end(), [end]),
    toggleMute: useCallback(() => {
      const next = !muted;
      callRef.current?.setMuted(next);
      setMuted(next);
    }, [muted]),
    readLevels: useCallback(() => callRef.current?.levels() ?? { visitor: 0, assistant: 0 }, []),
  };
}
