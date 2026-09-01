namespace DesktopAssistant.Core.Configuration;

public sealed class AppSettings
{
    public const string SectionName = "App";

    public bool AutoStartEnabled { get; set; } = false;
    public string Language { get; set; } = "es";
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool ShowAvatarOnStartup { get; set; } = true;
}
