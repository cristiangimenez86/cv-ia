# CV-IA

Bilingual (ES/EN) CV site for Cristian Gimenez with an AI chat that answers as his digital version. Live at https://cv.cristiangimenez.com.

## Layout

- `content/{es,en}/sections/*.md`: source of truth for the CV and the chat. Never hardcode CV content in components.
- `frontend/`: Next.js App Router. The browser calls same-origin routes only; Next proxies them to the API.
- `backend/`: .NET 10 API (`CvIa.Api`, `Application`, `Domain`, `Infrastructure`). All OpenAI calls live here.
- `infra/docker-compose.yml`: Nginx, web, API and pgvector.
- `openspec/`: specs and changes. Use the `/opsx:*` commands for new features.
- `docs/local-integration.md`: local setup, environment variables and limits.

## Commands

```bash
npm run dev             # web on 3000, API on 8080, simulated chat, no credentials
npm run test            # frontend and backend tests
npm run lint            # linters, frontend boundary, ATS and section ID checks
npm run build
npm run verify:cv-pages # needs both apps running
```

## How the chat works

1. `OpenAiChatCompletionService` asks a scope model which part of the latest message belongs to an interview. RAG retrieval runs in parallel and is discarded if the message is declined or trimmed.
2. `RagChatContextBuilder` builds the search query. Only short messages that depend on the previous question are searched together with it.
3. `OpenAiChatPromptBuilder` holds the scope rules, the voice and the grounding rules.
4. `AllowlistChatOutputPolicy` checks the reply. `ChatSafeFallbackResponseGenerator` has the redirects, and `ChatOfferReply` recognizes replies such as "el primero".

## Rules for chat changes

- The chat speaks as Cristian in the first person, and says it is an AI version of him when asked.
- It must never invent anecdotes, motives, feelings, lessons or other people's reactions, nor commit him to offers, amounts, dates or calls.
- Interview answers live in `content/{es,en}/sections/hr-interview-simulation.md`. Each `## ` block is indexed whole: keep it under 1,800 characters and both languages in sync. Only write facts that Cristian has given.
- Tone rules go in the prompt builder, not in the content.
- After editing content, rebuild the API image and reindex the RAG (`docs/api/internal-rag-ingestion.md`). Content that the site shows also needs a new web image.
- If a course, date or job changes, update the PDFs too: `scripts/generate-two-page-cv.py --sync-downloads` and `scripts/generate-ats-cv.py`. Generate them on Windows so they keep the Segoe UI font.

## Security

- This repository is public: no secrets, salary figures, confidential clients or private network details.
- The API key never reaches the browser.
- Visitor-facing errors must not mention providers, keys, configuration or billing.
