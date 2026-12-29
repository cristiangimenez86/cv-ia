import test from "node:test";
import assert from "node:assert/strict";
import { requestChatCompletion } from "../src/lib/chat/chatClient.ts";

function mockCompletion(t) {
  return t.mock.method(globalThis, "fetch", async () =>
    Response.json({ message: { content: "Una respuesta sobre el CV." } }),
  );
}

test("sends the conversation for a follow-up without UI greetings or errors", async (t) => {
  const fetch = mockCompletion(t);
  const firstQuestion = { role: "user", content: "¿Qué tecnologías usaste en PayRetailers?" };
  const firstAnswer = { role: "assistant", content: "Usé .NET, Azure Service Bus y Kubernetes." };
  const followUp = { role: "user", content: "¿Y cuál usaste para los despliegues?" };

  const response = await requestChatCompletion(followUp.content, "es", [
    { role: "assistant", content: "Hola", localOnly: true },
    firstQuestion,
    firstAnswer,
    { role: "assistant", content: "Error de conexión", localOnly: true },
  ]);

  assert.equal(response.ok, true);
  const [, options] = fetch.mock.calls[0].arguments;
  assert.deepEqual(JSON.parse(options.body), {
    lang: "es",
    messages: [firstQuestion, firstAnswer, followUp],
  });
});

test("keeps the latest 20 messages at most, within the character budget", async (t) => {
  const fetch = mockCompletion(t);
  const history = Array.from({ length: 25 }, (_, index) => ({
    role: index % 2 ? "assistant" : "user",
    content: `message ${index}`,
  }));

  await requestChatCompletion("latest", "en", history);
  await requestChatCompletion("x".repeat(4_001), "en", [
    { role: "user", content: "old" },
    { role: "assistant", content: "y".repeat(4_001) },
  ]);

  const payloads = fetch.mock.calls.map(({ arguments: args }) => JSON.parse(args[1].body));
  assert.equal(payloads[0].messages.length, 20);
  assert.equal(payloads[0].messages[0].content, "message 6");
  assert.equal(payloads[0].messages.at(-1).content, "latest");
  assert.deepEqual(payloads[1].messages.map(({ content }) => content.length), [4_000, 4_000]);
  assert.equal(payloads[1].messages.at(-1).role, "user");
});
