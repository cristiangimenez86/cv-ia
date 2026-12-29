using System.Text;
using CvIa.Domain.Rag;

namespace CvIa.Infrastructure.Rag.Chunking;

/// <summary>
/// Splits a <see cref="RagSourceDocument"/> into <see cref="RagChunk"/> instances bounded by
/// <c>maxChunkChars</c>. A <c>## </c> heading always starts a new chunk, so a question and its answer are
/// embedded together. Sections over the budget are split by paragraph and repeat their heading;
/// paragraphs larger than the budget are sliced into fixed-size pieces.
/// </summary>
public static class RagChunker
{
    private const string ParagraphSeparator = "\n\n";
    private const string SectionStart = "\n## ";

    public static IReadOnlyList<RagChunk> ChunkDocument(RagSourceDocument doc, int maxChunkChars = 1800)
    {
        if (string.IsNullOrWhiteSpace(doc.Text))
        {
            return [];
        }

        var chunks = new List<RagChunk>();
        var chunkIndex = 0;

        foreach (var section in SplitSections(doc.Text.Replace("\r\n", "\n", StringComparison.Ordinal)))
        {
            AddSection(chunks, doc, section, maxChunkChars, ref chunkIndex);
        }

        return chunks;
    }

    private static IEnumerable<string> SplitSections(string text)
    {
        var start = 0;
        int next;
        while ((next = text.IndexOf(SectionStart, start, StringComparison.Ordinal)) >= 0)
        {
            yield return text[start..next];
            start = next + 1;
        }

        yield return text[start..];
    }

    private static void AddSection(List<RagChunk> chunks, RagSourceDocument doc, string section, int maxChunkChars, ref int chunkIndex)
    {
        var paragraphs = section.Split(ParagraphSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var headingLine = section.TrimStart().Split('\n', 2)[0].Trim();
        var heading = headingLine.StartsWith("## ", StringComparison.Ordinal) ? headingLine : "";
        var current = new StringBuilder(maxChunkChars);

        foreach (var paragraph in paragraphs)
        {
            if (paragraph.Length > maxChunkChars)
            {
                FlushCurrent(chunks, doc, current, ref chunkIndex);
                AddSlicedParagraph(chunks, doc, paragraph, maxChunkChars, ref chunkIndex);
                continue;
            }

            if (current.Length == 0)
            {
                current.Append(paragraph);
                continue;
            }

            if (current.Length + ParagraphSeparator.Length + paragraph.Length <= maxChunkChars)
            {
                current.Append(ParagraphSeparator).Append(paragraph);
            }
            else
            {
                FlushCurrent(chunks, doc, current, ref chunkIndex);
                if (heading.Length > 0 && heading.Length + ParagraphSeparator.Length + paragraph.Length <= maxChunkChars)
                {
                    current.Append(heading).Append(ParagraphSeparator);
                }

                current.Append(paragraph);
            }
        }

        FlushCurrent(chunks, doc, current, ref chunkIndex);
    }

    private static void FlushCurrent(List<RagChunk> chunks, RagSourceDocument doc, StringBuilder current, ref int chunkIndex)
    {
        if (current.Length == 0)
        {
            return;
        }

        var text = current.ToString().Trim();
        current.Clear();
        if (text.Length == 0)
        {
            return;
        }

        chunks.Add(new RagChunk(doc.SourceId, doc.DocumentKey, doc.Lang, doc.SectionId, chunkIndex++, text));
    }

    private static void AddSlicedParagraph(List<RagChunk> chunks, RagSourceDocument doc, string paragraph, int maxChunkChars, ref int chunkIndex)
    {
        for (var i = 0; i < paragraph.Length; i += maxChunkChars)
        {
            var length = Math.Min(maxChunkChars, paragraph.Length - i);
            var part = paragraph.Substring(i, length).Trim();
            if (part.Length == 0)
            {
                continue;
            }

            chunks.Add(new RagChunk(doc.SourceId, doc.DocumentKey, doc.Lang, doc.SectionId, chunkIndex++, part));
        }
    }
}
