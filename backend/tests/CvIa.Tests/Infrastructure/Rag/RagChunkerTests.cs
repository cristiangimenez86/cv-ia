using CvIa.Domain.Rag;
using CvIa.Infrastructure.Rag.Chunking;
using Xunit;

namespace CvIa.Tests.Infrastructure.Rag;

public sealed class RagChunkerTests
{
    private static RagSourceDocument Doc(string text) => new("cv", "doc", "es", "doc", text);

    [Fact]
    public void ChunkDocument_starts_a_chunk_at_each_heading_and_keeps_the_answer_with_its_question()
    {
        var chunks = RagChunker.ChunkDocument(Doc("# Title\r\n\r\n## Q1\r\nAlso: Q1b\r\n\r\nA1\r\n\r\nA1 more\r\n\r\n## Q2\r\n\r\nA2"));

        Assert.Equal(["# Title", "## Q1\nAlso: Q1b\n\nA1\n\nA1 more", "## Q2\n\nA2"], chunks.Select(c => c.Text));
        Assert.Equal([0, 1, 2], chunks.Select(c => c.ChunkIndex));
    }

    [Fact]
    public void ChunkDocument_repeats_the_heading_when_a_section_exceeds_the_budget()
    {
        var a = new string('a', 60);
        var b = new string('b', 60);

        var chunks = RagChunker.ChunkDocument(Doc($"## Q\n\n{a}\n\n{b}"), maxChunkChars: 80);

        Assert.Equal([$"## Q\n\n{a}", $"## Q\n\n{b}"], chunks.Select(c => c.Text));
    }

    [Fact]
    public void ChunkDocument_without_headings_still_groups_paragraphs()
    {
        var chunks = RagChunker.ChunkDocument(Doc("one\n\ntwo"));

        Assert.Equal(["one\n\ntwo"], chunks.Select(c => c.Text));
    }
}
