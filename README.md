# CV + AI Chat (cv-ia) 🧑‍💻🤖

A **web CV** you can actually interact with:

- 🌍 A clean, bilingual CV website (EN/ES)
- 💬 A chat powered by AI so recruiters or tech leads can ask questions and get **grounded answers based on the CV content**
- 🎙️ Voice calls with the same digital version of Cristian
- 📅 A form to arrange an interview, which reaches him by email

This repo is meant to be a **public, reviewable “living CV”**: not just a PDF, but a small product showcasing engineering quality, UX, and safe AI integration.

## Quickstart 🚀

- **Run locally**: start here → `docs/local-integration.md`
- **Frontend env**: `frontend/.env.example`
- **Backend config**: `backend/src/CvIa.Api/appsettings.json`
- **Heads-up for `/`**: the root path now auto-detects the best locale from `Accept-Language` and the `NEXT_LOCALE` cookie, then 307-redirects to `/es` or `/en` (see `docs/architecture/locale-autodetect.md`).

## What you can do here ✨

- ✅ **Browse the CV** like a modern website (fast, readable, ATS-friendly)
- 📄 **Download the CV as PDF**
- 🔎 **Ask questions in chat** (“What projects did you build with Azure?”, “What’s your experience with microservices?”) and get answers constrained to the CV
- 🎙️ **Talk to it**: call from the browser, in Spanish or English, with a live transcript of both sides
- 📅 **Arrange an interview**: leave your contact details in the chat or after a call

## AI (Chat) 🤖

- 🧠 The current provider is **OpenAI**
- 🧩 The backend is designed so the chat capability can be extended to **other providers** without rewriting the whole product (provider integration is isolated behind a service boundary)
- 🛡️ The chat is built with **safety and predictability** in mind (scope-limited to the CV and with server-side guardrails)

### Voice calls 🎙️

- The browser connects to OpenAI over **WebRTC**. The backend creates each session, so the API key and the instructions never reach the page.
- The voice is synthetic, and it says that it is an AI when asked. It follows the same grounding rules as the text chat.
- The backend ends every call itself. By default each visitor has 15 minutes per day, and all visitors share 120.

### Interview requests 📅

- When someone wants to arrange an interview, the chat shows a short form. Only the visitor can send it.
- Details are **stored first and emailed after**, with retries, so a mail failure does not lose a contact.
- The conversation is included unless the visitor unticks the box.
- The form stays hidden until mail delivery is configured.

Settings and local setup for both: `docs/local-integration.md`. Design notes: `openspec/changes/voice-chat/` and `openspec/changes/interview-contact/`.

## CV content 📝

All website text lives in **Markdown** (plus a small `site.json` for profile/navigation). This keeps the CV:

- ✍️ **Easy to edit/review** in PRs
- 🌐 **Bilingual-friendly** (EN/ES)
- 🔎 **Machine-readable** so the chat/AI can answer using the CV text as its grounding source

The PDF files in `output/pdf/` have two versions per language: the designed two-page CV (`cv-cristian-gimenez-{es|en}.pdf`) and a two-page, single-column version for application systems (`cv-cristian-gimenez-{es|en}-ats.pdf`). The frontend copies both editions into `public/cv/` on `npm run dev` and `npm run build`. After regenerating PDFs during development, run `npm --prefix frontend run predev` to refresh them. The API still serves the designed version independently.

The web and PDF editions share their introduction and focus areas from the frontmatter in each language's `about.md`. The PDF generators also read the skills, highlights and updated project results from the section Markdown. The two-page editions keep a shorter selection of details than the full web CV.

Run `python scripts/generate-two-page-cv.py --sync-downloads` to regenerate the designed PDFs and refresh the files served by the API. Run `python scripts/generate-ats-cv.py` to regenerate the single-column PDFs.

## Repository map 🧭

- 🗂️ **`content/`**: CV content (EN/ES) as markdown + `site.json` (profile, navigation, links)
  - `content/{en|es}/sections/*.md`
  - `content/site.json`
- 🎨 **`frontend/`**: the CV website UI (renders the content, sections, download button, locale/theme)
- 🧱 **`backend/`**: the API for the CV, chat, voice calls and interview requests
- 🐳 **`infra/`**: local infrastructure dependencies (Docker Compose)
- 🧾 **`openspec/`**: spec-driven development artifacts (proposals, designs, specs, tasks)
- 📚 **`docs/`**: product/architecture notes and “how things work”

## Specs & product docs 📌

- 🧩 **OpenSpec changes (work items)** live under `openspec/changes/`
- 🧠 **Shared specs** live under `openspec/specs/`
- 🏗️ **Product/architecture docs** live under `docs/`

## Want to run it locally? 🧪

If you want the technical setup, start here:

- `docs/local-integration.md`
- `frontend/.env.example`
- `backend/src/CvIa.Api/appsettings.json`
