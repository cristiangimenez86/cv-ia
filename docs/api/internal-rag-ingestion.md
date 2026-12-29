# Internal RAG ingestion (operator-only)

This document describes the **internal** ingestion endpoint used to build and refresh the RAG index (pgvector).

## Endpoint

- `POST /internal/v1/rag/reindex`
- Base URL from inside the API container: `http://127.0.0.1:8080`
- Base URL (inside Docker network): `http://api:8080`

This endpoint is **not** routed through the public reverse-proxy (`8055`) and is not exposed via the Next.js `/api/*` proxy.

## Authentication

- Header: `X-Rag-Ingestion-Key: <secret>`
- Secret is read from config key `Rag:IngestionApiKey` (environment variable `Rag__IngestionApiKey` in Portainer).

If `Rag:IngestionApiKey` is empty, the endpoint returns **503**.

## Request body

```json
{
  "mode": "incremental",
  "sourceIds": ["cv"]
}
```

- **mode**
  - `incremental`: reindex only the selected sources (or **all** configured sources if `sourceIds` omitted)
  - `full`: clear and rebuild all configured sources
- **sourceIds**
  - optional array of `Rag:Sources[].Id`

## Responses

- `200 OK`: returns per-source counts and duration
- `401 Unauthorized`: missing/invalid `X-Rag-Ingestion-Key`
- `409 Conflict`: ingestion already in progress (single-flight)
- `503 Service Unavailable`: ingestion not configured or RAG DB unavailable

## Editing the interview answers

`content/{lang}/sections/hr-interview-simulation.md` is used for retrieval only and is not rendered on the site.

- Each question is a block starting with `## `, followed by alternative wordings and the answer. The chunker starts a new chunk at every `## `, so keep each block under 1,800 characters and it is indexed whole.
- Write answers in the first person, the way they would be said aloud. Tone rules belong in `OpenAiChatPromptBuilder`, not in this file.
- Keep both languages in sync, and reindex after editing.
- The repository is public and citations return snippets of these blocks: do not include salary figures, confidential clients or third-party data.
