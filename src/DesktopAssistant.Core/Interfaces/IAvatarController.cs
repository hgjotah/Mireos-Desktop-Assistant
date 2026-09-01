using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Controls the desktop avatar: state, animation, movement, and reactions.
/// </summary>
public interface IAvatarController
{
    AvatarState CurrentState { get; }
    bool IsVisible { get; }

    void Show();
    void Hide();
    void SetState(AvatarState state);
    void MoveTo(double x, double y);
    void MoveToScreenPosition(double normalizedX, double normalizedY);
    void StartWandering();
    void StopWandering();
    void PlayReaction(AvatarState reaction, int durationMs = 2000);
    void SetTopmost(bool topmost);
    void ShowThought(string text);
    void LockState(AvatarState state);
    void UnlockState();
    void Shutdown();
}
