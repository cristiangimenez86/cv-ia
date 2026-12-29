namespace CvIa.Application.Configuration;

/// <summary>Voice calls, available whenever there is an API key. Credentials and base URL come from <see cref="OpenAiChatOptions"/>.</summary>
public sealed class VoiceChatOptions
{
    public const string SectionName = "VoiceChat";

    public string Model { get; set; } = "gpt-live-1.2";

    /// <summary>Used on the Spanish site. Argentine voices: <c>hornero</c> and <c>compas</c> (masculine), <c>calandria</c> (feminine).</summary>
    public string Voice { get; set; } = "hornero";

    /// <summary>Used on the English site. North American voices: <c>meridian</c> (masculine), <c>gleam</c> (feminine).</summary>
    public string EnglishVoice { get; set; } = "meridian";

    /// <summary>A call is shorter when less time is left for the visitor or for the day.</summary>
    public int MaxCallSeconds { get; set; } = 900;

    /// <summary>Total for all visitors in a UTC day.</summary>
    public int MaxSecondsPerDay { get; set; } = 7200;

    /// <summary>Total for one visitor, identified by network address, in a UTC day.</summary>
    public int MaxSecondsPerVisitorPerDay { get; set; } = 900;

    public int MaxConcurrentCalls { get; set; } = 2;

    /// <summary>Closes a call when nobody has spoken for this long.</summary>
    public int InactivitySeconds { get; set; } = 60;
}
