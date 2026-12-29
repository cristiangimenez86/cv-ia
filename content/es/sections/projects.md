## CV interactivo con IA
**2026 – Presente**

Esta misma web. Además de leer mi CV, podés preguntarle a mi versión digital lo que preguntarías en una primera entrevista, por texto o por llamada de voz. La desarrollé con IA a partir de especificaciones en OpenSpec, que están en el repositorio junto con el código.

**Arquitectura:**
- Navegador — Chat y voz por WebRTC
- Web — Next.js y React
- API — .NET 10
- Datos e IA — PostgreSQL, pgvector y OpenAI

**Decisiones técnicas:**
- **Respuestas fundamentadas:** El chat busca con RAG en mi CV y en respuestas que preparé, con la instrucción de no inventar lo que falta.
- **Temas y seguridad:** Un paso previo filtra lo que no corresponde a una entrevista y cada respuesta de texto se revisa antes de mostrarla.
- **Voz controlada por el servidor:** La API crea, supervisa y termina cada llamada. La clave de OpenAI nunca llega al navegador.
- **Gasto acotado:** Los mensajes y los minutos de voz tienen topes diarios que se aplican en el servidor.

**Tecnologías:** .NET 10, Next.js, React, TypeScript, PostgreSQL, pgvector, OpenAI, WebRTC, Docker, OpenSpec

[Ver código en GitHub](https://github.com/cristiangimenez86/cv-ia)
