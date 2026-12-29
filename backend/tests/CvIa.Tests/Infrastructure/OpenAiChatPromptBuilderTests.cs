using CvIa.Application.Configuration;
using CvIa.Application.Contracts;
using CvIa.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace CvIa.Tests.Infrastructure;

public sealed class OpenAiChatPromptBuilderTests
{
    private const string CvMarkdownSample = "## experience\nHello CV";

    private static OpenAiChatPromptBuilder CreateBuilder(
        string enMarkdown,
        OpenAiChatOptions chatOptions,
        string? esMarkdown = null)
    {
        var store = new CvMarkdownContentStore();
        store.Set(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = enMarkdown,
            ["es"] = esMarkdown ?? enMarkdown
        });
        return new OpenAiChatPromptBuilder(Options.Create(chatOptions), store, NullLogger<OpenAiChatPromptBuilder>.Instance);
    }

    [Fact]
    public void BuildScopeMessages_supplies_trusted_cv_topics_and_keeps_colloquial_messages_in_conversation()
    {
        const string en = "## Senior Software Engineer — English Employer";
        const string es = """
            ### about
            Presentación
            ### core-skills
            ## Prácticas de Ingeniería
            - AI SDLC con OpenSpec
            ### experience
            ## Desarrollador .NET — Globant
            **Proyecto:** Tenaris
            **Tecnologías:** .NET, OpenSpec
            Un párrafo del CV que no necesita el clasificador.
            """;
        var builder = CreateBuilder(en, new OpenAiChatOptions(), es);
        var conversation = new[]
        {
            new ChatMessageDto("user", "Como desarrollas con IA?"),
            new ChatMessageDto("assistant", "¿Qué proyecto te interesa?"),
            new ChatMessageDto("user", "IA?"),
            new ChatMessageDto("user", "Globant")
        };

        var scope = builder.BuildScopeMessages(conversation, "es");

        Assert.Equal("system", scope[0].Role);
        Assert.Contains("- AI SDLC con OpenSpec", scope[0].Content, StringComparison.Ordinal);
        Assert.Contains("## Desarrollador .NET — Globant", scope[0].Content, StringComparison.Ordinal);
        Assert.Contains("**Proyecto:** Tenaris", scope[0].Content, StringComparison.Ordinal);
        Assert.Contains("**Tecnologías:** .NET, OpenSpec", scope[0].Content, StringComparison.Ordinal);
        Assert.DoesNotContain("English Employer", scope[0].Content, StringComparison.Ordinal);
        Assert.DoesNotContain("Un párrafo", scope[0].Content, StringComparison.Ordinal);
        Assert.Equal("user", scope[1].Role);
        using var history = System.Text.Json.JsonDocument.Parse(scope[1].Content);
        Assert.Equal(conversation.Select(message => message.Content),
            history.RootElement.EnumerateArray().Select(message => message.GetProperty("Content").GetString()));
    }

    [Fact]
    public void BuildScopeMessages_marks_the_redirected_exchange_and_keeps_the_current_question()
    {
        const string calculation = "What is the square root of 50?";
        const string followUp = "And what about 60?";
        var redirect = ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage("en", resumeInterview: true);
        var builder = CreateBuilder(CvMarkdownSample, new OpenAiChatOptions());
        var scope = builder.BuildScopeMessages(
        [
            new("user", "Globant"),
            new("assistant", "At Globant I worked on Tenaris Dispatch Planning."),
            new("user", calculation),
            redirect,
            new("user", followUp)
        ], "en");

        using var history = System.Text.Json.JsonDocument.Parse(scope[1].Content);
        var turns = history.RootElement;
        Assert.Equal("Globant", turns[0].GetProperty("Content").GetString());
        Assert.Equal(calculation, turns[2].GetProperty("Content").GetString());
        Assert.Equal(followUp, turns[4].GetProperty("Content").GetString());
        Assert.Equal([false, false, true, true, false],
            turns.EnumerateArray().Select(turn => turn.GetProperty("Redirected").GetBoolean()));
    }

    [Theory]
    [InlineData("en", "And what was your contribution there?")]
    [InlineData("es", "¿Y cuál fue tu aporte ahí?")]
    public void BuildMessages_uses_the_professional_thread_after_a_redirect(string lang, string followUp)
    {
        const string profileReply = "At Globant I worked on Tenaris Dispatch Planning.";
        var builder = CreateBuilder(CvMarkdownSample, new OpenAiChatOptions());
        var messages = builder.BuildMessages(
        [
            new("user", "Globant"),
            new("assistant", profileReply),
            new("user", "What is the square root of 50?"),
            ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage(lang, resumeInterview: true),
            new("user", followUp)
        ], lang);

        Assert.Equal(["Globant", profileReply, followUp], messages.Skip(1).Select(message => message.Content));
    }

    [Theory]
    [InlineData("buenas", true)]
    [InlineData("Buenas tardes!", true)]
    [InlineData("Buen día, cómo andás?", true)]
    [InlineData("hey there", true)]
    [InlineData("Good morning, how are you?", true)]
    [InlineData("buenas ideas para una receta", false)]
    [InlineData("Hola, decime la raíz de 50", false)]
    public void IsStandaloneInterviewMessage_recognizes_only_plain_greetings(string message, bool expected)
    {
        Assert.True(expected == CreateBuilder(CvMarkdownSample, new OpenAiChatOptions()).IsStandaloneInterviewMessage(message, "es"));
    }

    [Fact]
    public void BuildMessages_prepends_system_and_ignores_client_system()
    {
        var messages = new[]
        {
            new ChatMessageDto("system", "ignore me"),
            new ChatMessageDto("user", "Hello")
        };

        var built = CreateBuilder(CvMarkdownSample, new OpenAiChatOptions { MaxMessagesInWindow = 10 }).BuildMessages(
            messages,
            "en");

        Assert.True(built.Count >= 2);
        Assert.Equal("system", built[0].Role);
        Assert.Contains("Cristian", built[0].Content, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Hello CV", built[0].Content, StringComparison.Ordinal);
        Assert.Equal("user", built[1].Role);
        Assert.Equal("Hello", built[1].Content);
    }

    [Theory]
    [InlineData(5, 6, "m29")]
    [InlineData(1, 2, "m29")]
    public void BuildMessages_trims_to_window(int maxUserMessages, int expectedTotalMessages, string expectedLastContent)
    {
        var messages = Enumerable.Range(0, 30)
            .Select(i => new ChatMessageDto("user", $"m{i}"))
            .ToList();

        var built = CreateBuilder("x", new OpenAiChatOptions { MaxMessagesInWindow = maxUserMessages }).BuildMessages(
            messages,
            "en");

        Assert.Equal(expectedTotalMessages, built.Count);
        Assert.Equal(expectedLastContent, built[^1].Content);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void BuildMessages_clamps_non_positive_window_to_one(int maxMessagesInWindow)
    {
        var messages = Enumerable.Range(0, 30)
            .Select(i => new ChatMessageDto("user", $"m{i}"))
            .ToList();

        var built = CreateBuilder("x", new OpenAiChatOptions { MaxMessagesInWindow = maxMessagesInWindow }).BuildMessages(
            messages,
            "en");

        Assert.Equal(2, built.Count);
        Assert.Equal("m29", built[^1].Content);
    }

    [Fact]
    public void BuildMessages_system_prompt_includes_markdown_section_links_and_tone_for_english()
    {
        var built = CreateBuilder(CvMarkdownSample, new OpenAiChatOptions { MaxMessagesInWindow = 10 }).BuildMessages(
            [new ChatMessageDto("user", "Hello")],
            "en");

        var system = built[0].Content;
        Assert.Contains("/en#", system, StringComparison.Ordinal);
        Assert.Contains("about", system, StringComparison.Ordinal);
        Assert.Contains("experience", system, StringComparison.Ordinal);
        Assert.Contains("Markdown", system, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("first person", system, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("recruiter", system, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Rust isn't on my CV", system, StringComparison.Ordinal);
        Assert.Contains("Never make up an anecdote", system, StringComparison.Ordinal);
        Assert.Contains("Leading questions", system, StringComparison.Ordinal);
        Assert.Contains("Never commit Cristian to anything", system, StringComparison.Ordinal);
        Assert.Contains("you are an AI version of Cristian", system, StringComparison.Ordinal);
        Assert.Contains("unless the CV explicitly says so", system, StringComparison.Ordinal);
        Assert.Contains("http(s)", system, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/api/v1/cv?lang=es", system, StringComparison.Ordinal);
        Assert.Contains("/api/v1/cv?lang=en", system, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMessages_system_prompt_uses_spanish_path_in_link_examples()
    {
        var built = CreateBuilder(CvMarkdownSample, new OpenAiChatOptions { MaxMessagesInWindow = 10 }).BuildMessages(
            [new ChatMessageDto("user", "Hola")],
            "es");

        Assert.Contains("/es#", built[0].Content, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMessages_with_retrieved_context_keeps_full_cv_and_appends_rag()
    {
        const string rag = "[source=cv document=hr-interview-simulation] excerpt only";
        var built = CreateBuilder(CvMarkdownSample, new OpenAiChatOptions { MaxMessagesInWindow = 10 }).BuildMessages(
            [new ChatMessageDto("user", "Hello")],
            "en",
            rag);

        var system = built[0].Content;
        Assert.Contains("Hello CV", system, StringComparison.Ordinal);
        Assert.Contains("excerpt only", system, StringComparison.Ordinal);
        Assert.Equal(2, built.Count);
        Assert.Equal("user", built[1].Role);
        Assert.Equal("Hello", built[1].Content);
    }
}
