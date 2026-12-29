import assert from "node:assert/strict";
import { execFileSync, spawnSync } from "node:child_process";
import { setTimeout } from "node:timers/promises";

const environment = {
  ...process.env,
  POSTGRES_PASSWORD: "database-test-only",
  BACKEND_API_ACCESS_TOKEN: "backend-test-only",
  OPENAI_API_KEY: "stub-test-only",
  RAG_CONNECTION_STRING: "",
  NGINX_TRUSTED_PROXY_CIDRS: ""
};

function stackConfig(overrides = {}) {
  const json = execFileSync("docker", ["compose", "-f", "infra/docker-compose.yml", "config", "--format", "json"], {
    encoding: "utf8",
    env: { ...environment, ...overrides }
  });
  return JSON.parse(json);
}

const defaults = stackConfig();
assert.equal(defaults.services.api.environment.ConnectionStrings__Rag,
  "Host=pgvector;Port=5432;Database=cvia;Username=cvia");
assert.equal(defaults.services.api.environment.PGPASSWORD, defaults.services.pgvector.environment.POSTGRES_PASSWORD);
assert.equal(defaults.services.proxy.environment.NGINX_TRUSTED_PROXY_CIDRS, "");

const customConnection = "Host=database.example;Database=custom";
const trustedPeers = "192.0.2.10/32 2001:db8::4/128";
const customized = stackConfig({
  RAG_CONNECTION_STRING: customConnection,
  NGINX_TRUSTED_PROXY_CIDRS: trustedPeers
});
assert.equal(customized.services.api.environment.ConnectionStrings__Rag, customConnection);

const proxy = customized.services.proxy;
// Compose emits escaped dollars in config output and unescapes them when it starts a container.
const command = proxy.command.map(argument => argument.replaceAll("$$", "$"));
const container = execFileSync("docker", [
  "run", "--detach", "--add-host", "cv:127.0.0.1",
  "--env", `NGINX_TRUSTED_PROXY_CIDRS=${proxy.environment.NGINX_TRUSTED_PROXY_CIDRS}`,
  proxy.image, ...command
], { encoding: "utf8" }).trim();
assert.match(container, /^[a-f0-9]{64}$/);

try {
  let configuration = "";
  for (let attempt = 0; attempt < 20; attempt++) {
    const result = spawnSync("docker", ["exec", container, "nginx", "-T"], { encoding: "utf8" });
    if (result.status === 0 && result.stdout.includes("set_real_ip_from 192.0.2.10/32;")) {
      configuration = result.stdout;
      break;
    }
    await setTimeout(500);
  }
  if (!configuration) {
    const logs = spawnSync("docker", ["logs", container], { encoding: "utf8" });
    assert.fail(`Nginx did not load the ingress configuration.\n${logs.stdout}${logs.stderr}`);
  }
  assert.match(configuration, /real_ip_header X-Forwarded-For;/);
  assert.match(configuration, /real_ip_recursive on;/);
  assert.match(configuration, /set_real_ip_from 2001:db8::4\/128;/);
  assert.match(configuration, /limit_req_zone \$chat_rate_key zone=cv_chat/);
} finally {
  execFileSync("docker", ["rm", "-f", container], { stdio: "ignore" });
}

console.log("Compose credential compatibility and Nginx trusted ingress validation passed.");
