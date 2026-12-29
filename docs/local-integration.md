# Local integration and production configuration

## Local development

From the repository root, run `npm --prefix frontend ci`, then `npm run dev`. The CV listens on `http://localhost:3000` and the API listens on `http://localhost:8080`. The default development configuration uses simulated chat with RAG disabled and requires no credentials.

The browser calls the same-origin routes `GET /health`, `GET /api/v1/cv?lang=en|es`, and `POST /api/v1/chat/completions`. Next.js forwards those requests to `BACKEND_INTERNAL_URL` (default `http://127.0.0.1:8080`). When the API requires a bearer, set the same private value in `BACKEND_API_ACCESS_TOKEN` for Next.js and `ApiAccess__Token` for ASP.NET Core. Rotate any value previously embedded in a browser build. Set CORS origins explicitly if a separate trusted browser application needs to call ASP.NET Core directly.

For local testing with real chat, provide `OpenAiChat__UseStubChatService=false`, `OpenAiChat__ApiKey`, and `OpenAiChat__OpenAiProjectId` for an `sk-proj-` key, through the backend runtime environment. Keep those values private. Restart the backend after editing CV markdown because the chat loads the content at startup.

### Voice calls

Voice is available whenever the API has a provider key. To try it locally, store the key outside the repository, from the repository root. The command asks for the key so that it does not stay in the shell history:

```powershell
dotnet user-secrets set "OpenAiChat:ApiKey" (Read-Host "API key" -MaskInput) --project backend/src/CvIa.Api
```

Calls work without `OpenAiChat:OpenAiProjectId` because an `sk-proj-` key already belongs to a project. Set it only to use real text chat too. A wrong value makes the provider reject the call with `invalid_project`.

Then run `npm run dev`, open `http://localhost:3000/es`, open the chat and press the sound wave button. Browsers allow the microphone only on `localhost` or HTTPS. `OpenAiChat:UseStubChatService` controls text chat only; calls are always real and are billed.

Settings are under `VoiceChat`: `Voice` (`hornero`, `compas` or `calandria` for Argentine Spanish), `EnglishVoice` (`meridian`, used on the English site), `Model`, `MaxCallSeconds` (900, or the time left if it is less), `MaxSecondsPerDay` (7200), `MaxSecondsPerVisitorPerDay` (900), `MaxConcurrentCalls` (2) and `InactivitySeconds` (60). The API ends each call itself. The daily time is stored in PostgreSQL when RAG is enabled and in memory otherwise. Visitor totals are always in memory, by IPv4 address or IPv6 /64, and reset when the API restarts. Next.js forwards the address that Nginx resolved, so `NGINX_TRUSTED_PROXY_CIDRS` must be correct in production; otherwise all visitors share one visitor limit. See `openspec/changes/voice-chat/design.md` for the provider limits and prices.

### Interview contact form

Visitors can leave their details from the chat, and the API emails them to the site owner. The form is hidden until mail delivery is configured. `npm run dev` needs no credentials: it writes each email to `.local/mail` as an `.eml` file. With simulated chat, write a message such as "quiero coordinar una entrevista" to open the form, or use the button at the top of the chat.

To send real email locally, create an [app password](https://support.google.com/accounts/answer/185833) for the Gmail account and store both values outside the repository:

```powershell
dotnet user-secrets set "InterviewContact:SmtpUser" (Read-Host "Gmail address") --project backend/src/CvIa.Api
dotnet user-secrets set "InterviewContact:SmtpPassword" (Read-Host "App password" -MaskInput) --project backend/src/CvIa.Api
```

Settings are under `InterviewContact`: `Recipient` (defaults to `SmtpUser`), `SmtpHost` (`smtp.gmail.com`), `SmtpPort` (587), `MaxPerVisitorPerDay` (3) and `MaxPerDay` (20). TLS is always required. Contacts are stored in the `interview_contacts` table when RAG is enabled and in memory otherwise. Nothing deletes them automatically. An email that fails is retried after 1, 2, 4... minutes, at most every six hours; `emailed_at` is empty until it is sent.

## Docker and Portainer

`infra/docker-compose.yml` serves the public app and health check through Nginx on port `8055`. Next and ASP.NET Core communicate over the internal application network. Only the API joins the internal database network. The API has a separate outbound network for the OpenAI service.

Set these values in the private environment for the stack before redeploying.

| Variable | Purpose |
|---|---|
| `BACKEND_API_ACCESS_TOKEN` | Shared bearer between Next and the API. |
| `POSTGRES_PASSWORD` | PostgreSQL credential. For existing volumes, change the database role password as part of the credential rotation. |
| `RAG_CONNECTION_STRING` | Optional Npgsql connection string override. The default uses `pgvector:5432`, database and username `cvia`, and the password from `POSTGRES_PASSWORD`. |
| `OPENAI_API_KEY` | Dedicated OpenAI project credential for the API. |
| `OPENAI_PROJECT_ID` | Project ID required for an `sk-proj-` key. |
| `OPENAI_ORG_ID` | Optional OpenAI organization ID. |
| `RAG_INGESTION_API_KEY` | Optional separate credential for operator-only RAG reindexing. Leave empty to disable operator access. |
| `CONTACT_SMTP_USER`, `CONTACT_SMTP_PASSWORD` | Optional Gmail address and app password for interview contact emails. Leave empty to hide the form. |
| `CONTACT_RECIPIENT` | Optional address that receives them. Defaults to `CONTACT_SMTP_USER`. |
| `NGINX_TRUSTED_PROXY_CIDRS` | Space-separated source IPs or CIDR ranges of trusted ingress proxies that send `X-Forwarded-For`. Leave empty when clients connect directly to Nginx. |

Terminate HTTPS at the public ingress. When Nginx is behind an ingress proxy, set `NGINX_TRUSTED_PROXY_CIDRS` to the narrow source addresses Nginx receives traffic from. The trusted ingress must set or append the client address in `X-Forwarded-For`. The per-IP limit uses Nginx's resolved client address. Forwarded addresses from other peers are ignored.

## Limits

- The frontend proxy, Nginx, and Kestrel accept request bodies up to 128 KiB. ASP.NET Core allows 75 seconds for chat and five minutes for operator reindexing. Next allows 80 seconds for the chat proxy.
- Chat admits three requests concurrently per API instance and 500 attempts per UTC day when PostgreSQL and RAG are enabled. The daily allowance is stored in PostgreSQL, shared across API processes, and retained across restarts. Local mode without RAG uses an in-memory 24-hour window. Rejected capacity requests return HTTP 429.
- Configure the limits with `CHAT_MAX_CONCURRENT_REQUESTS`, `CHAT_MAX_REQUESTS_PER_DAY` and `CHAT_PROXY_REQUESTS_PER_MINUTE` in Compose. Native settings are under `OpenAiChat:RateLimiting`.
- The quota measures admitted chat requests. A request can include an embedding and provider retries, and administrative reindexing has its own authorization. Set the budget and alerts in the OpenAI project as well. OpenAI project budgets are notification thresholds.

## Operator RAG requests

Send `POST /internal/v1/rag/reindex` with the `X-Rag-Ingestion-Key` header and a JSON body such as `{"mode":"incremental","sourceIds":["cv"]}`. An authorized operator can call the endpoint from inside the API container at `http://127.0.0.1:8080`. See [the operator API](api/internal-rag-ingestion.md) for the request and response contract.

## Verification

- `npm run verify:health` checks the development API. For Docker set `BACKEND_HEALTH_URL=http://localhost:8055/health`.
- `npm run verify:cv-pages` checks the ES and EN pages, the 404 CSP and partial PDF downloads through the built frontend.
- `node scripts/verify-infra-config.mjs` checks Compose credential compatibility and validates the trusted ingress configuration in Nginx.
- `npm run verify` runs the local linters, builds, and tests.
