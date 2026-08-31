namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Manages auto-start with Windows (registry-based).
/// </summary>
public interface IAutoStartService
{
    bool IsAutoStartEnabled();
    void EnableAutoStart();
    void DisableAutoStart();
}
