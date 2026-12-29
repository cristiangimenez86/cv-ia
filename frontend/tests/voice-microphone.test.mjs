import test from "node:test";
import assert from "node:assert/strict";
import { createMicrophoneGate, openMicrophone } from "../src/lib/voice/microphone.ts";

const ANDROID = "Mozilla/5.0 (Linux; Android 10; K) Chrome/159.0.0.0 Mobile Safari/537.36";
const IPHONE = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_7 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/27.0.1 Mobile/15E148 Safari/604.1";
const DESKTOP = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/159.0.0.0 Safari/537.36";

function setup(labels = [], { denied = false } = {}) {
  const opened = [];
  return {
    opened,
    devices: {
      enumerateDevices: async () => labels.map((label) => ({ kind: "audioinput", label })),
      getUserMedia: async ({ audio }) => {
        if (denied) throw new DOMException("denied", "NotAllowedError");
        const stream = { echo: audio.echoCancellation, noise: audio.noiseSuppression, stopped: false, othersOpen: opened.some((s) => !s.stopped) };
        stream.getTracks = () => [{ stop: () => { stream.stopped = true; } }];
        opened.push(stream);
        return stream;
      },
    },
  };
}

test("stays out of call mode on an Android phone without headphones", async () => {
  const { devices, opened } = setup(["Default", "Speakerphone", "Headset earpiece"]);
  const { stream, hearsSpeaker } = await openMicrophone(devices, ANDROID);
  assert.deepEqual([stream.echo, stream.noise, hearsSpeaker, opened.length], [false, true, true, 1]);
});

for (const headset of ["Wired headset", "Bluetooth headset", "USB audio"]) {
  test(`uses call mode on Android with ${headset}`, async () => {
    const { devices, opened } = setup(["Default", "Speakerphone", headset]);
    const { stream, hearsSpeaker } = await openMicrophone(devices, ANDROID);
    assert.deepEqual([stream.echo, stream.othersOpen, hearsSpeaker], [true, false, false]);
    assert.equal(opened[0].stopped, true);
  });
}

// On iPhones the loudspeaker depends on it: without echo cancellation Safari may use the earpiece.
for (const [name, agent] of [["iPhones", IPHONE], ["computers", DESKTOP]]) {
  test(`keeps echo cancellation on ${name}`, async () => {
    const { devices, opened } = setup(["Default", "Speakerphone"]);
    const { stream, hearsSpeaker } = await openMicrophone(devices, agent);
    assert.deepEqual([stream.echo, hearsSpeaker, opened.length], [true, false, 1]);
  });
}

test("reports a denied microphone", async () => {
  for (const agent of [ANDROID, DESKTOP]) {
    await assert.rejects(openMicrophone(setup([], { denied: true }).devices, agent), { name: "NotAllowedError" });
  }
});

test("closes the microphone while the other side speaks and shortly after", () => {
  const gate = createMicrophoneGate(true);
  assert.equal(gate.isOpen(0, 1000), true);
  assert.equal(gate.isOpen(0.3, 1050), false);
  assert.equal(gate.isOpen(0, 1500), false);
  assert.equal(gate.isOpen(0, 1650), true);
});

test("stays closed when muted and allows interruptions with echo cancellation", () => {
  const gate = createMicrophoneGate(false);
  assert.equal(gate.isOpen(0.5, 1000), true);
  gate.setMuted(true);
  assert.equal(gate.isOpen(0, 5000), false);
  gate.setMuted(false);
  assert.equal(gate.isOpen(0, 5001), true);
});
