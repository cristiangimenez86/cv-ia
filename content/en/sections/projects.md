## Interactive CV with AI
**2026 – Present**

This very website. Besides reading my CV, you can ask my digital version what you would ask in a first interview, by text or in a voice call. I developed it with AI from OpenSpec specifications, which are in the repository along with the code.

**Architecture:**
- Browser — Chat and voice over WebRTC
- Web — Next.js and React
- API — .NET 10
- Data and AI — PostgreSQL, pgvector and OpenAI

**Technical decisions:**
- **Grounded answers:** The chat uses RAG to search my CV and answers I prepared, with instructions not to make up what is missing.
- **Scope and safety:** A first step filters out what does not belong in an interview, and every text reply is checked before it is shown.
- **Server-controlled voice:** The API creates, supervises and ends every call. The OpenAI key never reaches the browser.
- **Bounded cost:** Messages and voice minutes have daily limits, enforced on the server.

**Technologies:** .NET 10, Next.js, React, TypeScript, PostgreSQL, pgvector, OpenAI, WebRTC, Docker, OpenSpec

[View code on GitHub](https://github.com/cristiangimenez86/cv-ia)
