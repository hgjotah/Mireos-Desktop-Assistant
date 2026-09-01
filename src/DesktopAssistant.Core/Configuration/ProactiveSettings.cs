namespace DesktopAssistant.Core.Configuration;

public sealed class ProactiveSettings
{
    public const string SectionName = "Proactive";

    public bool Enabled { get; set; } = true;
    public int CheckIntervalMinutes { get; set; } = 5;
    public int SuggestionCooldownMinutes { get; set; } = 60;
    public int DesktopFileThreshold { get; set; } = 15;
    public int DownloadsFileThreshold { get; set; } = 30;
    public int UnorganizedImageThreshold { get; set; } = 20;
    public List<string> AdditionalObservedPaths { get; set; } = new();
}
