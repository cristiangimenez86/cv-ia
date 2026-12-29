using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CvIa.Application;
using CvIa.Application.Configuration;
using CvIa.Application.Contracts;
using CvIa.Application.Rag;
using CvIa.Infrastructure.OpenAi;
using CvIa.Infrastructure.Services;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Rag.Services;

/// <summary>
/// Builds RAG context for chat completions: embeds the latest user message (plus the previous question when
/// the latest one is a short follow-up that depends on it), retrieves matching chunks,
/// formats them into a single markdown block, and produces matching citations.
/// </summary>
public sealed partial class RagChatContextBuilder(
    IOptions<RagOptions> ragOptions,
    IOptions<OpenAiChatOptions> openAiOptions,
    IRagRetrievalService retrieval,
    IOpenAiEmbeddingsClient embeddings) : IChatRagContextBuilder
{
    private const int CitationSnippetMaxLength = 240;
    private const int MinContextBudgetChars = 200;
    private const int CharsPerToken = 4;
    private const int ShortFollowUpMaxChars = 60;

    public async Task<ChatRagContext> BuildAsync(ChatRequestDto request, string normalizedLang, CancellationToken cancellationToken)
    {
        var rag = ragOptions.Value;
        if (!rag.Enabled)
        {
            return ChatRagContext.Empty;
        }

        var lastUser = RetrievalQueryOrNull(request);
        if (lastUser is null)
        {
            return ChatRagContext.Empty;
        }

        var maxMessageChars = Math.Max(MinContextBudgetChars, openAiOptions.Value.MaxMessageChars);
        var queryText = ChatInputNormalizer.NormalizeAndTruncate(lastUser, maxMessageChars);

        var queryEmbedding = await embeddings.CreateEmbeddingAsync(queryText, rag.EmbeddingModel, cancellationToken);
        var chunks = await retrieval.RetrieveAsync(normalizedLang, queryEmbedding, rag.TopK, cancellationToken);
        if (chunks.Count == 0)
        {
            return ChatRagContext.Empty;
        }

        var maxChars = Math.Clamp(
            rag.MaxRetrievedContextTokens,
            MinContextBudgetChars / CharsPerToken,
            OpenAiChatPromptBuilder.MaxRetrievedChars / CharsPerToken) * CharsPerToken;
        var contextBuilder = new StringBuilder();
        var citations = new List<ChatCitationDto>(chunks.Count);
        var currentChars = 0;

        foreach (var chunk in chunks)
        {
            var block = FormatContextBlock(chunk);
            if (currentChars + block.Length + 2 > maxChars)
            {
                break;
            }

            if (contextBuilder.Length > 0)
            {
                contextBuilder.Append("\n\n");
                currentChars += 2;
            }

            contextBuilder.Append(block);
            currentChars += block.Length;
            citations.Add(BuildCitation(chunk, normalizedLang));
        }

        if (contextBuilder.Length == 0)
        {
            return ChatRagContext.Empty;
        }

        return new ChatRagContext(contextBuilder.ToString(), citations);
    }

    /// <summary>
    /// "And why?" has no topic of its own, so short follow-ups are searched together with the previous question.
    /// Short questions with their own topic ("Do you know Kafka?") are searched alone, because the previous
    /// topic would outrank theirs. The latest message goes first and declined questions are skipped.
    /// </summary>
    public static string? RetrievalQueryOrNull(ChatRequestDto request)
    {
        var messages = request.Messages;
        var last = LastUserIndex(messages, messages.Count - 1);
        if (last < 0 || string.IsNullOrWhiteSpace(messages[last].Content))
        {
            return null;
        }

        var latest = messages[last].Content.Trim();
        var acceptsOffer = ChatOfferReply.AcceptsLatestOffer(messages);
        if (acceptsOffer && !ChatSafeFallbackResponseGenerator.IsResumeRedirect(messages[last - 1].Content.Trim()))
        {
            // The offer names the topics; "the first one" does not.
            return messages[last - 1].Content.Trim();
        }

        if (!acceptsOffer && (latest.Length > ShortFollowUpMaxChars || !DependsOnPreviousQuestion().IsMatch(latest)))
        {
            return latest;
        }

        var previous = LastUserIndex(messages, last - 1);
        while (previous >= 0 && ChatSafeFallbackResponseGenerator.IsScopeRedirect(messages[previous + 1].Content?.Trim() ?? ""))
        {
            previous = LastUserIndex(messages, previous - 1);
        }

        return previous < 0 || string.IsNullOrWhiteSpace(messages[previous].Content)
            ? latest
            : $"{latest}\n{messages[previous].Content.Trim()}";
    }

    /// <summary>Openers ("y", "and"), references ("ahí", "there") and bare questions or confirmations ("why?", "dale").</summary>
    [GeneratedRegex(
        @"\A[¿¡\s]*(?:y|e|pero|entonces|and|but|so)\b" +
        @"|\b(?:ah[ií]|all[ií]|all[aá]|eso|esos|esas|there|that|those)\b" +
        @"|\A[¿¡\s]*(?:por qu[eé]|c[oó]mo|cu[aá]ndo|cu[aá]nto|why|how|when|contame m[aá]s|tell me more|m[aá]s detalles?|dale|s[ií]|ok|okay|yes|sure|go ahead)[\s?!.]*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DependsOnPreviousQuestion();

    private static int LastUserIndex(IReadOnlyList<ChatMessageDto> messages, int from)
    {
        for (var i = from; i >= 0; i--)
        {
            if (string.Equals(messages[i].Role, "user", StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static string FormatContextBlock(Domain.Rag.RagRetrievedChunk chunk)
    {
        var header = string.Create(
            CultureInfo.InvariantCulture,
            $"[source={chunk.SourceId} document={chunk.DocumentKey} section={chunk.SectionId ?? string.Empty} score={chunk.Score:F3}]");

        return $"{header}\n{chunk.Text}".Trim();
    }

    private static ChatCitationDto BuildCitation(Domain.Rag.RagRetrievedChunk chunk, string normalizedLang)
    {
        var sourceId = chunk.SourceId.Equals("cv", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(chunk.SectionId)
            ? $"content/{normalizedLang}/sections/{chunk.SectionId}.md"
            : $"rag/{chunk.SourceId}/{chunk.DocumentKey}";

        var title = chunk.SectionId ?? chunk.DocumentKey;
        var snippet = chunk.Text.Length <= CitationSnippetMaxLength
            ? chunk.Text
            : chunk.Text[..CitationSnippetMaxLength];

        return new ChatCitationDto(sourceId, title, snippet);
    }
}
