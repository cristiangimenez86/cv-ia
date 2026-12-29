/** Chrome for Android lists headphones among the microphones, with these fixed English names. */
const ANDROID_HEADSETS = ["Wired headset", "Bluetooth headset", "USB audio"];

const PROCESSING: MediaTrackConstraints = { echoCancellation: true, noiseSuppression: true, autoGainControl: true };

export type Microphone = {
  stream: MediaStream;
  /** The microphone hears the call, so it must be closed while the other side speaks. */
  hearsSpeaker: boolean;
};

/**
 * Opens the microphone. Echo cancellation puts Android phones in call mode, where the sound is quiet, may come out of
 * the earpiece and does not follow the media volume. Without headphones it is left off there, so that the call plays
 * like any other media.
 */
export async function openMicrophone(devices: MediaDevices, userAgent: string): Promise<Microphone> {
  if (!/Android/i.test(userAgent)) {
    return { stream: await devices.getUserMedia({ audio: PROCESSING }), hearsSpeaker: false };
  }

  const stream = await devices.getUserMedia({ audio: { ...PROCESSING, echoCancellation: false } });
  // Device names are only visible once access is granted.
  const available = await devices.enumerateDevices().catch(() => []);
  if (!available.some(({ kind, label }) => kind === "audioinput" && ANDROID_HEADSETS.includes(label))) {
    return { stream, hearsSpeaker: true };
  }

  // Closed first: Chrome only enters call mode, which headset microphones need, when no microphone is open.
  for (const track of stream.getTracks()) track.stop();
  return { stream: await devices.getUserMedia({ audio: PROCESSING }), hearsSpeaker: false };
}

/** Loudness from which the other side counts as speaking, from 0 to 1. */
const SPEAKING_LEVEL = 0.02;
/** Covers pauses between words and the delay until the sound leaves the loudspeaker. */
const ECHO_TAIL_MS = 600;

/** Decides whether the microphone is open, from the visitor's mute button and the other side's voice. */
export function createMicrophoneGate(hearsSpeaker: boolean) {
  let muted = false;
  let closedUntil = 0;
  return {
    setMuted: (value: boolean) => {
      muted = value;
    },
    isOpen: (speakerLevel: number, now: number) => {
      if (hearsSpeaker && speakerLevel >= SPEAKING_LEVEL) closedUntil = now + ECHO_TAIL_MS;
      return !muted && now >= closedUntil;
    },
  };
}
