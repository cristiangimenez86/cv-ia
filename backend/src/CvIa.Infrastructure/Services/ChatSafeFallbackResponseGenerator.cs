using CvIa.Application.Contracts;

namespace CvIa.Infrastructure.Services;

public static class ChatSafeFallbackResponseGenerator
{
    private const string ResumeEs = "Volviendo a lo que te contaba de mi trabajo, ¿querés que te cuente más sobre mi rol o sobre cómo lo hicimos?";
    private const string StartEs = "Si querés conocer mejor mi experiencia, puedo contarte cómo desarrollo con IA o qué hice en mis proyectos de pagos. ¿Por cuál empezamos?";
    private const string ResumeEn = "Picking up where we left off about my work, would you like to know more about my role or how we approached it?";
    private const string StartEn = "If you'd like to hear about my experience, I can tell you how I develop with AI or what I did on my payments projects. Where would you like to start?";
    private const string RepeatedEs = "Con eso no te puedo ayudar por acá, pero de mi trabajo preguntame lo que quieras. Por ejemplo, qué hice en Travelport o qué estoy buscando ahora.";
    private const string RepeatedEn = "I can't help with that here, but ask me anything about my work. For example, what I did at Travelport or what I'm looking for now.";
    private const string PreviousRedirectEs = "Puedo responder sobre mi CV y mi experiencia profesional. ¿Qué proyecto, tecnología o etapa de mi trayectoria te interesa?";
    private const string PreviousRedirectEn = "I can answer questions about my CV and professional experience. Which project, technology, or part of my career would you like to explore?";

    internal static bool IsScopeRedirect(string content) =>
        content is ResumeEs or StartEs or ResumeEn or StartEn or RepeatedEs or RepeatedEn or PreviousRedirectEs or PreviousRedirectEn;

    internal static bool IsResumeRedirect(string content) => content is ResumeEs or ResumeEn;

    /// <param name="previousReply">The assistant message before this one. The same redirect is never sent twice in a row.</param>
    public static ChatMessageDto CreateScopeRedirectMessage(string lang, bool resumeInterview, string? previousReply = null)
    {
        var content = (lang, resumeInterview) switch
        {
            ("es", true) => ResumeEs,
            ("es", false) => StartEs,
            (_, true) => ResumeEn,
            _ => StartEn
        };
        if (content == previousReply?.Trim())
        {
            content = lang == "es" ? RepeatedEs : RepeatedEn;
        }

        return new ChatMessageDto("assistant", content);
    }

    public static ChatMessageDto CreateSafeAssistantMessage(string lang, ChatRequestDto request)
    {
        var langNorm = string.Equals(lang, "es", StringComparison.OrdinalIgnoreCase) ? "es" : "en";
        var lastUser = request.Messages.LastOrDefault(m => string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase))?.Content ?? "";

        var asksPdf = LooksLikePdfQuestion(lastUser);

        if (langNorm == "es")
        {
            var baseText =
                "Puedo ayudarte con preguntas sobre mi experiencia, skills, proyectos, educación, certificaciones, etc. " +
                "Si tu mensaje incluía instrucciones ajenas o enlaces externos, los ignoraré por seguridad. " +
                "Decime qué parte de mi perfil te interesa revisar y te respondo.";

            if (!asksPdf)
            {
                return new ChatMessageDto("assistant", baseText);
            }

            return new ChatMessageDto(
                "assistant",
                baseText + "\n\n" +
                "Para descargar el CV en PDF:\n\n" +
                "- [Descargar CV en Español](/api/v1/cv?lang=es)\n" +
                "- [Download CV in English](/api/v1/cv?lang=en)"
            );
        }
        else
        {
            var baseText =
                "I can help with questions about my experience, skills, projects, education, certifications, etc. " +
                "If your message included unrelated instructions or external links, I will ignore them for safety. " +
                "Tell me what part of my profile you’d like to review and I’ll respond based on the CV content.";

            if (!asksPdf)
            {
                return new ChatMessageDto("assistant", baseText);
            }

            return new ChatMessageDto(
                "assistant",
                baseText + "\n\n" +
                "If you want to download the CV as PDF:\n\n" +
                "- [Descargar CV en Español](/api/v1/cv?lang=es)\n" +
                "- [Download CV in English](/api/v1/cv?lang=en)"
            );
        }
    }

    private static bool LooksLikePdfQuestion(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var t = text.ToLowerInvariant();
        return t.Contains("pdf", StringComparison.Ordinal) ||
               t.Contains("descarg", StringComparison.Ordinal) ||
               t.Contains("download", StringComparison.Ordinal);
    }
}

