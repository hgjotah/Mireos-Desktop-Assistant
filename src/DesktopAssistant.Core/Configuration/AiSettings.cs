namespace DesktopAssistant.Core.Configuration;

public sealed class AiSettings
{
    public const string SectionName = "Ai";

    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://openrouter.ai/api/v1/chat/completions";
    public string Model { get; set; } = "arcee-ai/trinity-large-preview:free";
    public int TimeoutSeconds { get; set; } = 60;
    public int MaxRetries { get; set; } = 3;
    public int MaxConversationHistory { get; set; } = 20;
    public double Temperature { get; set; } = 0.7;
}
