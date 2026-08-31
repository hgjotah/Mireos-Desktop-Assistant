namespace DesktopAssistant.Core.Configuration;

public sealed class AvatarSettings
{
    public const string SectionName = "Avatar";

    public string SpritesDirectory { get; set; } = "assets/sprites";
    public int FrameWidth { get; set; } = 32;
    public int FrameHeight { get; set; } = 32;
    public int AnimationFps { get; set; } = 10;
    public double MovementSpeed { get; set; } = 3.5;
    public double Gravity { get; set; } = 0.5;
    public bool Topmost { get; set; } = true;
    public bool EnableWandering { get; set; } = true;
    public int WanderIntervalMinSeconds { get; set; } = 8;
    public int WanderIntervalMaxSeconds { get; set; } = 20;
    public double Scale { get; set; } = 3.0;
}
