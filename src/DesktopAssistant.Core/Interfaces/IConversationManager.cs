using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Manages the conversation state: pending clarifications,
/// confirmation tracking, and conversation context.
/// </summary>
public interface IConversationManager
{
    AiResponse? PendingAction { get; }
    bool IsWaitingForClarification { get; }
    bool IsWaitingForConfirmation { get; }

    void SetPendingAction(AiResponse response);
    void SetWaitingForClarification(string question);
    AiResponse? ConsumePendingAction();
    void ClearPendingState();
    bool IsAffirmativeResponse(string userMessage);
    bool IsNegativeResponse(string userMessage);
}
