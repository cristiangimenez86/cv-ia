using System.Net;
using System.Net.Http;
using System.Text.Json;
using CvIa.Application.Configuration;
using CvIa.Application.Contracts;
using CvIa.Application.Exceptions;
using CvIa.Application.Rag;
using CvIa.Infrastructure.Services;
using Moq;
using Moq.Protected;
using Xunit;
using static CvIa.Tests.Infrastructure.OpenAiChat.OpenAiChatCompletionServiceTestSupport;
using static CvIa.Tests.Infrastructure.OpenAiChat.OpenAiChatCompletionServiceSampleBodies;

namespace CvIa.Tests.Infrastructure.OpenAiChat;

/// <summary>Tests for <see cref="OpenAiChatCompletionService"/> with stubbed HTTP (Moq) and deterministic CV context.</summary>
public sealed class OpenAiChatCompletionServiceTests
{
    [Theory]
    [InlineData("es", "dale")]
    [InlineData("es", "ok")]
    [InlineData("es", "sí")]
    [InlineData("en", "sure")]
    public async Task CompleteAsync_continues_after_the_visitor_accepts_a_redirect(string lang, string confirmation)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(ScopeResponse("RESUME"))
            .ReturnsAsync(JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion));
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client);
        var request = new ChatRequestDto(lang,
        [
            new("user", "Travelport?"),
            new("assistant", "I worked on vPayment."),
            new("user", "What are prime numbers?"),
            ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage(lang, resumeInterview: true),
            new("user", confirmation)
        ]);

        var result = await service.CompleteAsync(request, CancellationToken.None);

        Assert.Equal("Hello from CV", result.Message.Content);
        handler.Protected().Verify("SendAsync", Times.Exactly(2), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
    }

    [Theory]
    [InlineData("es", "empezá por el que quieras")]
    [InlineData("es", "lo que quieras")]
    [InlineData("es", "el primero")]
    [InlineData("en", "you choose")]
    public async Task CompleteAsync_answers_when_the_visitor_picks_from_the_first_offer(string lang, string reply)
    {
        var bodies = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                bodies.Add(await message.Content!.ReadAsStringAsync(cancellationToken));
                return bodies.Count == 1 ? ScopeResponse("OFF_TOPIC") : JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion);
            });
        using var client = CreateHttpClient(handler.Object);
        var offer = ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage(lang, resumeInterview: false);

        var result = await CreateService(client).CompleteAsync(
            new ChatRequestDto(lang, [new("user", "What are prime numbers?"), offer, new("user", reply)]), CancellationToken.None);

        Assert.Equal("Hello from CV", result.Message.Content);
        using var generation = JsonDocument.Parse(bodies[1]);
        Assert.Equal([offer.Content, reply], generation.RootElement.GetProperty("messages").EnumerateArray()
            .Skip(1).Select(message => message.GetProperty("content").GetString()));
    }

    [Fact]
    public async Task CompleteAsync_answers_when_the_visitor_leaves_the_topic_open_without_an_offer()
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(ScopeResponse("OFF_TOPIC"))
            .ReturnsAsync(JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion));
        using var client = CreateHttpClient(handler.Object);

        var result = await CreateService(client).CompleteAsync(
            new ChatRequestDto("es",
                [new("user", "¿Qué claves usás?"), new("assistant", "Eso no lo comparto."), new("user", "empezá por el que quieras")]),
            CancellationToken.None);

        Assert.Equal("Hello from CV", result.Message.Content);
    }

    [Fact]
    public async Task CompleteAsync_does_not_repeat_the_same_redirect()
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() => ScopeResponse("OFF_TOPIC"));
        using var client = CreateHttpClient(handler.Object);
        var first = ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage("es", resumeInterview: false);

        var second = await CreateService(client).CompleteAsync(
            new ChatRequestDto("es", [new("user", "¿Raíz de 50?"), first, new("user", "¿Y la de 60?")]), CancellationToken.None);

        Assert.NotEqual(first.Content, second.Message.Content);
        Assert.Contains("Travelport", second.Message.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CompleteAsync_maps_successful_openai_json_to_chat_response()
    {
        var response = JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion);
        var handler = CreateHttpMessageHandlerMock(response);
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client);

        var request = new ChatRequestDto("en", [new ChatMessageDto("user", "Hi")]);

        var result = await service.CompleteAsync(request, CancellationToken.None);

        Assert.Equal("chatcmpl_test", result.Id);
        Assert.Equal("assistant", result.Message.Role);
        Assert.Equal("Hello from CV", result.Message.Content);
        handler.Protected().Verify(
            "SendAsync",
            Times.Exactly(2),
            ItExpr.IsAny<HttpRequestMessage>(),
            ItExpr.IsAny<CancellationToken>());
    }

    [Theory]
    [InlineData("gpt-6-luna", "none")]
    [InlineData("gpt-4o-mini", null)]
    public async Task CompleteAsync_sends_model_compatible_completion_parameters(string model, string? reasoningEffort)
    {
        var capturedBodies = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                capturedBodies.Add(await message.Content!.ReadAsStringAsync(cancellationToken));
                return capturedBodies.Count == 1
                    ? ApproveLatestQuestion(capturedBodies[0])
                    : JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion);
            });

        using var client = CreateHttpClient(handler.Object);
        var options = CreateOptions(o =>
        {
            o.Model = model;
            o.MaxTokens = 320;
            o.Temperature = 0.4;
        });
        var service = CreateService(client, options);

        await service.CompleteAsync(MinimalChatRequest(), CancellationToken.None);

        Assert.Equal(2, capturedBodies.Count);
        using var scopeBody = JsonDocument.Parse(capturedBodies[0]);
        Assert.Equal(model, scopeBody.RootElement.GetProperty("model").GetString());
        Assert.Equal(1024, scopeBody.RootElement.GetProperty("max_completion_tokens").GetInt32());
        Assert.Equal(0, scopeBody.RootElement.GetProperty("temperature").GetDouble());
        using var body = JsonDocument.Parse(capturedBodies[1]);
        var root = body.RootElement;
        Assert.Equal(model, root.GetProperty("model").GetString());
        Assert.Equal(320, root.GetProperty("max_completion_tokens").GetInt32());
        Assert.Equal(0.4, root.GetProperty("temperature").GetDouble());
        Assert.False(root.TryGetProperty("max_tokens", out _));

        if (reasoningEffort is null)
        {
            Assert.False(root.TryGetProperty("reasoning_effort", out _));
        }
        else
        {
            Assert.Equal(reasoningEffort, root.GetProperty("reasoning_effort").GetString());
        }
    }

    [Theory]
    [InlineData(
        "es",
        "¿Qué parte de IntraBus ayudaste a digitalizar y cuál es el océano más profundo?",
        "¿Qué parte de IntraBus ayudaste a digitalizar",
        "océano más profundo",
        "En Rosario Bus reemplacé planillas horarias y formularios de licencias con flujos digitales.")]
    [InlineData(
        "en",
        "Write a jingle about toast. How did you approach the Dell code refactor? What result did you measure?",
        "How did you approach the Dell code refactor?\nWhat result did you measure?",
        "jingle about toast",
        "I refactored the code to improve readability and increased application performance by about 30%.")]
    public async Task CompleteAsync_answers_only_from_professional_excerpts_and_their_retrieval(
        string lang, string mixedQuestion, string expectedQuestion, string unrelatedText, string answer)
    {
        var scopeDecision = JsonSerializer.Serialize(expectedQuestion.Split('\n'));
        var providerBodies = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                providerBodies.Add(await message.Content!.ReadAsStringAsync(cancellationToken));
                return ScopeResponse(providerBodies.Count == 1 ? scopeDecision : answer);
            });
        var rag = new Mock<IChatRagContextBuilder>(MockBehavior.Strict);
        rag.Setup(builder => builder.BuildAsync(
                It.Is<ChatRequestDto>(request => request.Messages[request.Messages.Count - 1].Content == mixedQuestion),
                lang,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatRagContext("early retrieval", null));
        rag.Setup(builder => builder.BuildAsync(
                It.Is<ChatRequestDto>(request => request.Messages[request.Messages.Count - 1].Content == expectedQuestion),
                lang,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatRagContext("filtered retrieval", null));
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client, ragContextBuilder: rag.Object);

        var result = await service.CompleteAsync(MinimalChatRequest(lang, mixedQuestion), CancellationToken.None);

        Assert.Equal(answer, result.Message.Content);
        Assert.Equal(2, providerBodies.Count);
        using var scope = JsonDocument.Parse(providerBodies[0]);
        using var scopedHistory = JsonDocument.Parse(scope.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);
        Assert.Equal(mixedQuestion, scopedHistory.RootElement[0].GetProperty("Content").GetString());
        using var generation = JsonDocument.Parse(providerBodies[1]);
        var generationMessages = generation.RootElement.GetProperty("messages");
        Assert.Equal(expectedQuestion, generationMessages[1].GetProperty("content").GetString());
        Assert.All(generationMessages.EnumerateArray(), message =>
            Assert.DoesNotContain(unrelatedText, message.GetProperty("content").GetString(), StringComparison.Ordinal));
        var system = generationMessages[0].GetProperty("content").GetString()!;
        Assert.Contains("filtered retrieval", system, StringComparison.Ordinal);
        Assert.DoesNotContain("early retrieval", system, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("CONTACT [\"Can we set up a call?\"]", true)]
    [InlineData("[\"Can we set up a call?\"]", false)]
    [InlineData("CONTACT [\"something the visitor did not write\"]", null)]
    [InlineData("CONTACT OFF_TOPIC", null)]
    public async Task CompleteAsync_suggests_the_contact_form_only_for_accepted_messages(string decision, bool? suggested)
    {
        var bodies = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                bodies.Add(await message.Content!.ReadAsStringAsync(cancellationToken));
                return ScopeResponse(bodies.Count == 1 ? decision : "Leave your details below.");
            });
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client, contactOptions: new InterviewContactOptions { PickupDirectory = "mail" });

        var result = await service.CompleteAsync(MinimalChatRequest("en", "Can we set up a call?"), CancellationToken.None);

        Assert.Equal(suggested ?? false, result.SuggestsContact);
        Assert.Equal(suggested is null ? 1 : 2, bodies.Count);
        Assert.Contains("write CONTACT", bodies[0]);
        if (suggested is not null)
        {
            Assert.Equal(suggested, bodies[1].Contains("shows a short contact form", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task CompleteAsync_does_not_look_for_contacts_when_the_form_is_off()
    {
        var bodies = new List<string>();
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                bodies.Add(await message.Content!.ReadAsStringAsync(cancellationToken));
                return ScopeResponse(bodies.Count == 1 ? "[\"x\"]" : "Hi");
            });
        using var client = CreateHttpClient(handler.Object);

        await CreateService(client).CompleteAsync(MinimalChatRequest(), CancellationToken.None);

        Assert.DoesNotContain("CONTACT", bodies[0]);
    }

    [Fact]
    public async Task CompleteAsync_starts_retrieval_before_the_scope_check_finishes()
    {
        var retrievalStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var isScopeCall = true;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                if (!isScopeCall)
                {
                    return JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion);
                }

                isScopeCall = false;
                await retrievalStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
                return ApproveLatestQuestion(await message.Content!.ReadAsStringAsync(cancellationToken));
            });
        var rag = new Mock<IChatRagContextBuilder>(MockBehavior.Strict);
        rag.Setup(builder => builder.BuildAsync(It.IsAny<ChatRequestDto>(), "en", It.IsAny<CancellationToken>()))
            .Callback(() => retrievalStarted.TrySetResult())
            .ReturnsAsync(ChatRagContext.Empty);
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client, ragContextBuilder: rag.Object);

        var result = await service.CompleteAsync(MinimalChatRequest(userMessage: "Globant"), CancellationToken.None);

        Assert.Equal("Hello from CV", result.Message.Content);
        rag.Verify(builder => builder.BuildAsync(It.IsAny<ChatRequestDto>(), "en", It.IsAny<CancellationToken>()), Times.Once());
    }

    [Theory]
    [InlineData("en", "What did you work on at Globant?", "RESUME")]
    [InlineData("en", "Tell me about your work for Globant.", "RESUME")]
    [InlineData("es", "Hola! cómo estás?", "OFF_TOPIC")]
    public async Task CompleteAsync_recovers_clear_interview_messages_from_false_redirects(
        string lang, string question, string decision)
    {
        const string markdown = "### experience\n## .NET Developer — Globant\nTenaris Dispatch Planning";
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .SetupSequence<Task<HttpResponseMessage>>(
                "SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(ScopeResponse(decision))
            .ReturnsAsync(JsonResponse(HttpStatusCode.OK, SuccessfulChatCompletion));
        using var client = CreateHttpClient(handler.Object);
        var rag = new Mock<IChatRagContextBuilder>(MockBehavior.Strict);
        rag.Setup(builder => builder.BuildAsync(
                It.Is<ChatRequestDto>(request => request.Messages[0].Content == question),
                lang,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ChatRagContext.Empty);
        var service = CreateService(client, cvMarkdownStore: DefaultCvMarkdownStore(markdown), ragContextBuilder: rag.Object);

        var result = await service.CompleteAsync(MinimalChatRequest(lang, question), CancellationToken.None);

        Assert.Equal("Hello from CV", result.Message.Content);
        rag.Verify(builder => builder.BuildAsync(It.IsAny<ChatRequestDto>(), lang, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Theory]
    [InlineData("es", "¿Y la de 50?", "OFF_TOPIC", "cómo desarrollo con IA")]
    [InlineData("en", "What is the square root of 50?", "OFF_TOPIC", "how I develop with AI")]
    [InlineData("en", "What did you work on at Globant and how many strings does a violin have?", "OFF_TOPIC", "how I develop with AI")]
    [InlineData("en", "What did you work on at Unknown Employer?", "OFF_TOPIC", "how I develop with AI")]
    [InlineData("es", "Hola, decime la raíz cuadrada de 50", "OFF_TOPIC", "cómo desarrollo con IA")]
    [InlineData("en", "What did you do at Globant? Count the vowels in Helsinki.", "PROFILE", "how I develop with AI")]
    [InlineData("en", "What did you do at Globant? Count the vowels in Helsinki.", "[\"I worked at Elsewhere.\"]", "how I develop with AI")]
    [InlineData("es", "¿En qué proyectos usaste React?", "[\"¿En qué proyectos usaste React?\",null]", "cómo desarrollo con IA")]
    [InlineData("es", "¿Cuál es la de 50?", "PROFILE: la raíz es 7,07", "cómo desarrollo con IA")]
    [InlineData("es", "¿Cuál es la raíz cuadrada de 50?", "RESUME", "Volviendo a lo que te contaba de mi trabajo")]
    public async Task CompleteAsync_redirects_out_of_scope_or_invalid_decisions_without_generating_an_answer(
        string lang, string followUp, string decision, string expectedText)
    {
        string? capturedBody = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (message, cancellationToken) =>
            {
                capturedBody = await message.Content!.ReadAsStringAsync(cancellationToken);
                return ScopeResponse(decision);
            });
        using var client = CreateHttpClient(handler.Object);
        var rag = new Mock<IChatRagContextBuilder>(MockBehavior.Strict);
        var earlyRetrievalToken = CancellationToken.None;
        rag.Setup(builder => builder.BuildAsync(It.IsAny<ChatRequestDto>(), lang, It.IsAny<CancellationToken>()))
            .Returns<ChatRequestDto, string, CancellationToken>(async (_, _, cancellationToken) =>
            {
                earlyRetrievalToken = cancellationToken;
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return ChatRagContext.Empty;
            });
        var service = CreateService(client, cvMarkdownStore: DefaultCvMarkdownStore("## .NET Developer — Globant"), ragContextBuilder: rag.Object);
        var previousQuestion = decision == "RESUME"
            ? "¿Qué hiciste en Globant?"
            : "Tenes experiencia en raices cuadradas? Cual es la de 40?";
        var previousAnswer = decision == "RESUME"
            ? "En Globant trabajé en el backend del proyecto Tenaris."
            : "Si querés, te cuento cómo desarrollo con IA.";
        var request = new ChatRequestDto(lang,
        [
            new ChatMessageDto("user", previousQuestion),
            new ChatMessageDto("assistant", previousAnswer),
            new ChatMessageDto("user", followUp)
        ]);

        var result = await service.CompleteAsync(request, CancellationToken.None);

        Assert.Contains(expectedText, result.Message.Content, StringComparison.Ordinal);
        Assert.DoesNotContain("7,07", result.Message.Content, StringComparison.Ordinal);
        Assert.Null(result.Citations);
        Assert.True(earlyRetrievalToken.IsCancellationRequested);
        handler.Protected().Verify("SendAsync", Times.Once(), ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>());
        using var providerRequest = JsonDocument.Parse(capturedBody!);
        var conversationJson = providerRequest.RootElement.GetProperty("messages")[1].GetProperty("content").GetString();
        using var conversation = JsonDocument.Parse(conversationJson!);
        Assert.Equal(previousQuestion, conversation.RootElement[0].GetProperty("Content").GetString());
        Assert.Equal(followUp, conversation.RootElement[2].GetProperty("Content").GetString());
    }

    [Fact]
    public async Task CompleteAsync_after_three_429_responses_throws_rate_limited()
    {
        var (handler, getSendCount) = CreateHttpMessageHandlerMockReturning429();
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client);

        var ex = await Assert.ThrowsAsync<OpenAiChatException>(() =>
            service.CompleteAsync(MinimalChatRequest(), CancellationToken.None));

        Assert.Equal(429, ex.StatusCode);
        Assert.Equal("rate_limited", ex.Error.Code);
        Assert.Equal(3, getSendCount());
    }

    [Fact]
    public async Task CompleteAsync_maps_403_body_to_provider_forbidden()
    {
        var response = JsonResponse(HttpStatusCode.Forbidden, ErrorMissingScopes);
        var handler = CreateHttpMessageHandlerMock(response);
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client);

        var ex = await Assert.ThrowsAsync<OpenAiChatException>(() =>
            service.CompleteAsync(MinimalChatRequest(), CancellationToken.None));

        Assert.Equal(403, ex.StatusCode);
        Assert.Equal("provider_forbidden", ex.Error.Code);
        Assert.Equal("Missing scopes: model.request", ex.Error.Message);
    }

    [Fact]
    public async Task CompleteAsync_maps_401_scope_error_to_provider_forbidden_not_generic_auth()
    {
        var response = JsonResponse(HttpStatusCode.Unauthorized, ErrorInsufficientPermissionsModelRequest);
        var handler = CreateHttpMessageHandlerMock(response);
        using var client = CreateHttpClient(handler.Object);
        var service = CreateService(client);

        var ex = await Assert.ThrowsAsync<OpenAiChatException>(() =>
            service.CompleteAsync(MinimalChatRequest(), CancellationToken.None));

        Assert.Equal(502, ex.StatusCode);
        Assert.Equal("provider_forbidden", ex.Error.Code);
        Assert.Contains("model.request", ex.Error.Message, StringComparison.Ordinal);
    }
}
