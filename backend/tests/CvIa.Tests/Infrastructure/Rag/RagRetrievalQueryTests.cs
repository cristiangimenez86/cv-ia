using CvIa.Application.Contracts;
using CvIa.Infrastructure.Rag.Services;
using CvIa.Infrastructure.Services;
using Xunit;

namespace CvIa.Tests.Infrastructure.Rag;

public sealed class RagRetrievalQueryTests
{
    private const string Topic = "¿Por qué estarías abierto a un cambio?";

    [Fact]
    public void Short_follow_up_is_searched_with_the_previous_question()
    {
        var query = RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es",
            [new("user", Topic), new("assistant", "Por el desafío."), new("user", "¿Y qué te haría decir que no?")]));

        Assert.Equal($"¿Y qué te haría decir que no?\n{Topic}", query);
    }

    [Fact]
    public void Declined_questions_are_skipped()
    {
        var query = RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es",
        [
            new("user", Topic),
            new("assistant", "Por el desafío."),
            new("user", "¿Raíz de 50?"),
            ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage("es", resumeInterview: true),
            new("user", "¿Y qué más?")
        ]));

        Assert.Equal($"¿Y qué más?\n{Topic}", query);
    }

    [Theory]
    [InlineData("el primero")]
    [InlineData("lo que quieras")]
    [InlineData("empezá por el que quieras")]
    [InlineData("Dale, el segundo")]
    [InlineData("elegí vos")]
    [InlineData("the first one, please")]
    public void Picking_from_an_offer_searches_the_offered_topics(string message)
    {
        var offer = ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage("es", resumeInterview: false);

        Assert.Equal(offer.Content, RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es",
            [new("user", "¿Raíz de 50?"), offer, new("user", message)])));
    }

    [Theory]
    [InlineData("dale, decime la raíz de 50")]
    [InlineData("el primero de los números primos")]
    [InlineData("lo que quieras saber de cocina")]
    [InlineData("?")]
    public void An_acceptance_cannot_carry_another_request(string message)
    {
        var offer = ChatSafeFallbackResponseGenerator.CreateScopeRedirectMessage("es", resumeInterview: false);

        Assert.NotEqual(offer.Content, RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es",
            [new("user", "¿Raíz de 50?"), offer, new("user", message)])));
    }

    [Fact]
    public void Long_or_first_questions_are_searched_alone()
    {
        var longQuestion = new string('x', 61);

        Assert.Equal("Globant", RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es", [new("user", "Globant")])));
        Assert.Equal(longQuestion, RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es",
            [new("user", Topic), new("assistant", "ok"), new("user", longQuestion)])));
    }

    [Theory]
    [InlineData("¿Por qué?")]
    [InlineData("¿Y cuál fue tu aporte ahí?")]
    [InlineData("What did you do there?")]
    [InlineData("Contame más")]
    [InlineData("dale")]
    public void Dependent_messages_include_the_previous_question(string message)
    {
        Assert.Equal($"{message}\n{Topic}", Query(message));
    }

    [Theory]
    [InlineData("¿Tenés experiencia con Kafka?")]
    [InlineData("Qué hacés en tu tiempo libre?")]
    [InlineData("¿Por qué elegiste Barcelona?")]
    [InlineData("Do you know Kubernetes?")]
    [InlineData("Globant")]
    [InlineData("IA?")]
    public void Short_questions_with_their_own_topic_are_searched_alone(string message)
    {
        Assert.Equal(message, Query(message));
    }

    private static string? Query(string message) => RagChatContextBuilder.RetrievalQueryOrNull(new ChatRequestDto("es",
        [new("user", Topic), new("assistant", "Por el desafío."), new("user", message)]));
}
