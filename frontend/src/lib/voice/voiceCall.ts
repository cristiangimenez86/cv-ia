import { createMicrophoneGate, openMicrophone, type Microphone } from "./microphone";
import { parseTranscriptEvent, type TranscriptDelta } from "./transcript";
import { createVoiceSession, VoiceError } from "./voiceSession";

const ICE_GATHERING_TIMEOUT_MS = 3_000;
const CONNECT_TIMEOUT_MS = 15_000;
/** Gives the close request time to leave before the connection goes away. */
const CLOSE_FLUSH_MS = 400;
const GATE_INTERVAL_MS = 40;

export type VoiceCall = {
  maxSeconds: number;
  setMuted: (muted: boolean) => void;
  hangUp: () => void;
  /** Current loudness of each side, from 0 to 1. */
  levels: () => { visitor: number; assistant: number };
};

type VoiceCallOptions = {
  lang: string;
  signal: AbortSignal;
  onTranscript: (delta: TranscriptDelta) => void;
  /** The other side ended the call or the connection was lost. Not called after `hangUp`. */
  onDisconnected: () => void;
};

export function supportsVoiceCalls(): boolean {
  return typeof RTCPeerConnection !== "undefined" && Boolean(navigator.mediaDevices?.getUserMedia);
}

/** Resolves once both sides can hear each other. */
export async function startVoiceCall({ lang, signal, onTranscript, onDisconnected }: VoiceCallOptions): Promise<VoiceCall> {
  // Created before the first await so that it still counts as part of the visitor's click.
  const audioContext = new AudioContext();
  const player = new Audio();
  player.autoplay = true;
  let microphone: MediaStream | undefined;
  let peer: RTCPeerConnection | undefined;
  let channel: RTCDataChannel | undefined;
  let gateTimer: ReturnType<typeof setInterval> | undefined;
  let finished = false;

  const finish = () => {
    if (finished) return;
    finished = true;
    clearInterval(gateTimer);
    for (const track of microphone?.getTracks() ?? []) track.stop();
    player.pause();
    player.srcObject = null;
    void audioContext.close();
    if (channel?.readyState === "open") {
      channel.send(JSON.stringify({ type: "session.close" }));
      setTimeout(() => peer?.close(), CLOSE_FLUSH_MS);
    } else {
      peer?.close();
    }
  };

  try {
    // Asked for first: without a microphone no session is created or charged.
    const { stream, hearsSpeaker } = await requestMicrophone();
    microphone = stream;
    signal.throwIfAborted();
    const visitorLevel = meter(audioContext, microphone);
    let assistantLevel = () => 0;
    const gate = createMicrophoneGate(hearsSpeaker);
    const applyGate = () => {
      const open = gate.isOpen(assistantLevel(), performance.now());
      for (const track of stream.getAudioTracks()) track.enabled = open;
    };
    if (hearsSpeaker) gateTimer = setInterval(applyGate, GATE_INTERVAL_MS);

    peer = new RTCPeerConnection();
    for (const track of microphone.getTracks()) peer.addTrack(track, microphone);
    peer.addEventListener("track", ({ track, streams }) => {
      const remote = streams[0] ?? new MediaStream([track]);
      player.srcObject = remote;
      void player.play().catch(() => undefined);
      if (!finished) assistantLevel = meter(audioContext, remote);
    });

    channel = peer.createDataChannel("oai-events");
    channel.addEventListener("message", ({ data }) => {
      const delta = finished ? null : parseTranscriptEvent(data);
      if (delta) onTranscript(delta);
    });

    await peer.setLocalDescription(await peer.createOffer());
    await iceGathered(peer);
    signal.throwIfAborted();
    const session = await createVoiceSession(peer.localDescription?.sdp ?? "", lang, signal);
    signal.throwIfAborted();
    const connected = channelOpened(peer, channel, signal);
    await peer.setRemoteDescription({ type: "answer", sdp: session.sdp });
    await connected;

    const disconnected = () => {
      if (finished) return;
      finish();
      onDisconnected();
    };
    channel.addEventListener("close", disconnected);
    const connection = peer;
    connection.addEventListener("connectionstatechange", () => {
      if (connection.connectionState === "failed" || connection.connectionState === "closed") disconnected();
    });

    return {
      maxSeconds: session.maxSeconds,
      setMuted: (muted) => {
        gate.setMuted(muted);
        applyGate();
      },
      hangUp: finish,
      levels: () => finished
        ? { visitor: 0, assistant: 0 }
        : { visitor: visitorLevel(), assistant: assistantLevel() },
    };
  } catch (error) {
    finish();
    if (signal.aborted || error instanceof VoiceError) throw error;
    throw new VoiceError("unavailable");
  }
}

async function requestMicrophone(): Promise<Microphone> {
  try {
    return await openMicrophone(navigator.mediaDevices, navigator.userAgent);
  } catch (error) {
    const name = error instanceof DOMException ? error.name : "";
    throw new VoiceError(name === "NotAllowedError" || name === "SecurityError" ? "microphone_denied" : "microphone_missing");
  }
}

function iceGathered(peer: RTCPeerConnection): Promise<void> {
  return new Promise((resolve) => {
    if (peer.iceGatheringState === "complete") return resolve();
    const timer = setTimeout(resolve, ICE_GATHERING_TIMEOUT_MS);
    peer.addEventListener("icegatheringstatechange", () => {
      if (peer.iceGatheringState !== "complete") return;
      clearTimeout(timer);
      resolve();
    });
  });
}

function channelOpened(peer: RTCPeerConnection, channel: RTCDataChannel, signal: AbortSignal): Promise<void> {
  return new Promise((resolve, reject) => {
    const fail = () => reject(new VoiceError("unavailable"));
    const timer = setTimeout(fail, CONNECT_TIMEOUT_MS);
    channel.addEventListener("open", () => {
      clearTimeout(timer);
      resolve();
    }, { once: true });
    peer.addEventListener("connectionstatechange", () => {
      if (peer.connectionState === "failed") fail();
    });
    signal.addEventListener("abort", fail, { once: true });
  });
}

function meter(context: AudioContext, stream: MediaStream): () => number {
  const analyser = context.createAnalyser();
  analyser.fftSize = 512;
  context.createMediaStreamSource(stream).connect(analyser);
  const samples = new Float32Array(analyser.fftSize);
  return () => {
    analyser.getFloatTimeDomainData(samples);
    let sum = 0;
    for (const sample of samples) sum += sample * sample;
    return Math.min(1, Math.sqrt(sum / samples.length) * 5);
  };
}
