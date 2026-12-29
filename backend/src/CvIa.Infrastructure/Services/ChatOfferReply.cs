using System.Text.RegularExpressions;
using CvIa.Application.Contracts;

namespace CvIa.Infrastructure.Services;

/// <summary>
/// Recognizes replies to the topics that a scope redirect offers ("el primero", "lo que quieras", "dale").
/// They have no professional content of their own, so on their own they look off-topic.
/// </summary>
internal static partial class ChatOfferReply
{
    /// <summary>True when the latest message accepts or picks from the redirect that comes right before it.</summary>
    internal static bool AcceptsLatestOffer(IReadOnlyList<ChatMessageDto> messages) =>
        messages.Count >= 2 &&
        string.Equals(messages[^1].Role, "user", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(messages[^2].Role, "assistant", StringComparison.OrdinalIgnoreCase) &&
        ChatSafeFallbackResponseGenerator.IsScopeRedirect(messages[^2].Content?.Trim() ?? "") &&
        !string.IsNullOrWhiteSpace(messages[^1].Content) &&
        Reply().IsMatch(messages[^1].Content);

    /// <summary>True when the message leaves the topic to Cristian or picks one, even if nothing was offered.</summary>
    internal static bool IsMatch(string message) => Reply().IsMatch(message);

    // The whole message must match, so an acceptance cannot carry an unrelated request with it.
    [GeneratedRegex(
        @"\A[¿¡\s]*(?=\w)" +
        @"(?:(?:dale|ok|okay|s[ií]|claro|bueno|perfecto|yes|yeah|sure|go ahead)\b[\s,.!]*)?" +
        @"(?:(?:(?:empez[aá]|arranc[aá]|segu[ií]|contame|cont[aá]|habl[aá]me|start|begin|go|tell me)\s+)?(?:(?:por|con|sobre|de|with|about)\s+)?" +
        @"(?:(?:lo|el|la) que (?:vos )?(?:quieras|prefieras|te parezca|gustes)|por donde quieras|como quieras|cualquiera(?: de (?:los|las) dos)?" +
        @"|(?:el |la |lo )?(?:primer[oa]?|segund[oa]|[uú]ltim[oa])(?: tema| opci[oó]n)?|(?:los|las) dos|ambos|ambas" +
        @"|whatever you (?:want|like|prefer)|whichever(?: you (?:want|like|prefer))?|either(?: one)?|any(?: of them)?|both" +
        @"|the (?:first|second|last)(?: one| topic)?)" +
        @"|(?:vos )?(?:eleg[ií]|decid[ií])(?: vos)?|you (?:choose|pick|decide)|up to you)?" +
        @"[\s,.!?]*(?:por favor|please)?[\s.!?]*\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reply();
}
