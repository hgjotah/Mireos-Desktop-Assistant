using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Application.Services;

/// <summary>
/// Maps AI response intents/events to avatar visual reactions.
/// Acts as the bridge between the logical and visual worlds.
/// </summary>
public sealed class AvatarReactionService
{
    private readonly IAvatarController _avatar;
    private readonly ILogger<AvatarReactionService> _logger;

    public AvatarReactionService(IAvatarController avatar, ILogger<AvatarReactionService> logger)
    {
        _avatar = avatar;
        _logger = logger;
    }

    /// <summary>
    /// Triggers avatar reaction based on the AI response.
    /// </summary>
    public void ReactToResponse(AiResponse response)
    {
        _avatar.UnlockState();
        _avatar.PlayReaction(response.AvatarReaction, GetDuration(response));

        if (response.Mode == ResponseMode.ProactiveSuggestion)
        {
            // Move slightly toward center to get attention
            _avatar.MoveToScreenPosition(0.4, 0.9);
        }
    }

    /// <summary>
    /// Triggers avatar reaction for an action execution.
    /// </summary>
    public void ReactToAction(ActionExecutionResult result)
    {
        _avatar.UnlockState();
        if (result.Success)
        {
            if (result.ActionType == IntentType.DeleteFile)
            {
                // Play Eating, and after that play Happy
                _avatar.PlayReaction(AvatarState.Eating, 2000);
                Task.Delay(2000).ContinueWith(_ =>
                {
                    _avatar.PlayReaction(AvatarState.Happy, 1500);
                });
            }
            else if (result.ActionType == IntentType.OrganizePhotosByDate)
            {
                _avatar.PlayReaction(AvatarState.Interacting, 2000);
                Task.Delay(2000).ContinueWith(_ =>
                {
                    _avatar.PlayReaction(AvatarState.Happy, 2000);
                });
            }
            else
            {
                _avatar.PlayReaction(AvatarState.Happy, 2000);
            }
        }
        else
        {
            _avatar.PlayReaction(AvatarState.Alert, 2000);
        }
    }

    /// <summary>
    /// Signals that the AI is thinking.
    /// </summary>
    public void SignalThinking()
    {
        _avatar.LockState(AvatarState.Thinking);
    }

    /// <summary>
    /// Returns to idle state.
    /// </summary>
    public void SignalIdle()
    {
        _avatar.UnlockState();
    }

    private static int GetDuration(AiResponse response) => response.AvatarReaction switch
    {
        AvatarState.Thinking => 5000,
        AvatarState.Eating => 3000,
        AvatarState.Happy => 2000,
        AvatarState.Alert => 3000,
        AvatarState.Interacting => 2500,
        AvatarState.Jumping => 1000,
        _ => 2000
    };
}
