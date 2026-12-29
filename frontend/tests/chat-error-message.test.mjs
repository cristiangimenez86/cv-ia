import test from "node:test";
import assert from "node:assert/strict";
import { formatChatError } from "../src/components/chat/chatErrorMessage.ts";

const failure = (status, apiCode) => ({ ok: false, status, apiCode, apiMessage: "Check the provider API key" });

test("explains the daily limit without suggesting an immediate retry", () => {
  assert.match(formatChatError(failure(429, "chat_daily_limit"), "es"), /mañana/);
  assert.match(formatChatError(failure(429, "chat_daily_limit"), "en"), /tomorrow/);
  assert.match(formatChatError(failure(429, "chat_concurrency_limit"), "es"), /un minuto/);
});

test("never shows provider or configuration details to visitors", () => {
  const codes = ["provider_auth", "provider_forbidden", "provider_error", "rate_limited", undefined];
  for (const status of [0, 400, 401, 403, 429, 500, 502, 503, 504]) {
    for (const code of codes) {
      for (const locale of ["es", "en"]) {
        assert.doesNotMatch(
          formatChatError(failure(status, code), locale),
          /api|key|clave|token|factura|billing|backend|8080|\.env|proveedor|provider/i,
        );
      }
    }
  }
});
