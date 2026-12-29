import test from "node:test";
import assert from "node:assert/strict";
import { conversationToShare, isContactAvailable, sendContact } from "../src/lib/contact/contactClient.ts";
import { offerContactAfterCall, showContactForm } from "../src/lib/contact/contactMessages.ts";

const details = { name: "Ana", email: "ana@example.com", company: "", role: "", message: "", website: "" };
const reply = (t, response) => t.mock.method(globalThis, "fetch", async () => response());
const id = () => "form";
const spoken = (role, content, callId = "call") => ({ id: content, role, content, voice: { callId, endMs: 0 } });

test("sends the conversation only when it is given", async (t) => {
  const fetch = reply(t, () => new Response(null, { status: 202 }));
  assert.equal(await sendContact("es", details), null);
  assert.equal(await sendContact("es", details, [{ role: "user", content: "Hola" }]), null);
  const [first, second] = fetch.mock.calls.map(({ arguments: [, options] }) => JSON.parse(options.body));
  assert.deepEqual(first, { lang: "es", ...details });
  assert.deepEqual(second.conversation, [{ role: "user", content: "Hola" }]);
});

for (const [status, code, failure] of [
  [400, "invalid_request", "invalid"],
  [429, "contact_limit", "limit"],
  [429, "rate_limited", "unavailable"],
  [503, "contact_unavailable", "unavailable"],
]) {
  test(`maps ${status} ${code} to ${failure}`, async (t) => {
    reply(t, () => Response.json({ code }, { status }));
    assert.equal(await sendContact("es", details), failure);
  });
}

test("network failures do not throw", async (t) => {
  reply(t, () => { throw new TypeError("network"); });
  assert.equal(await sendContact("es", details), "unavailable");
  assert.equal(await isContactAvailable(), false);
});

test("shares recent messages without notices, within the API limits", () => {
  const messages = Array.from({ length: 50 }, (_, i) => ({ role: "user", content: `m${i}` }));
  const shared = conversationToShare([...messages, { role: "assistant", content: "notice", localOnly: true }]);
  assert.deepEqual([shared.length, shared[0].content, shared.at(-1).content], [40, "m10", "m49"]);
  const long = conversationToShare(Array.from({ length: 10 }, () => ({ role: "user", content: "x".repeat(4_000) })));
  assert.equal(long.length, 4);
});

test("keeps a single form, at the end, and does not close an open one", () => {
  const open = showContactForm([{ id: "a", role: "user", content: "Hola" }], "open", id);
  const moved = showContactForm([...open, { id: "b", role: "user", content: "Sigo" }], "invite", () => "other");
  assert.deepEqual(moved.map((message) => message.id), ["a", "b", "form"]);
  assert.equal(moved.at(-1).contactForm, "open");
  assert.equal(moved.at(-1).localOnly, true);
});

test("offers the form after a call", () => {
  const mode = (...messages) => offerContactAfterCall(messages, id).at(-1)?.contactForm;
  assert.equal(mode(spoken("assistant", "Hola")), undefined);
  assert.equal(mode(spoken("user", "Hola")), "invite");
  assert.equal(mode(spoken("user", "Quiero una entrevista"), spoken("assistant", "Vas a ver un formulario al cortar.")), "open");
  assert.equal(mode(spoken("assistant", "the form", "old"), spoken("user", "Hi")), "invite");
  assert.equal(mode(spoken("user", "Hi"), spoken("assistant", "I worked on a platform")), "invite");
});
