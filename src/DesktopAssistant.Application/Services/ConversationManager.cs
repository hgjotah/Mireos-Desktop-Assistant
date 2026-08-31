using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Application.Services;

/// <summary>
/// Tracks conversation state: pending clarifications, confirmation requests, and context.
/// </summary>
public sealed class ConversationManager : IConversationManager
{
    private AiResponse? _pendingAction;
    private bool _waitingForClarification;
    private bool _waitingForConfirmation;

    private static readonly HashSet<string> AffirmativeWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "sí", "si", "yes", "ok", "vale", "dale", "adelante", "confirmo",
        "hazlo", "procede", "confirmar", "afirmativo", "claro", "por supuesto",
        "perfecto", "venga", "de acuerdo"
    };

    private static readonly HashSet<string> NegativeWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "no", "nah", "cancel", "cancelar", "para", "detente", "stop",
        "olvídalo", "olvidalo", "dejalo", "déjalo", "nope", "negativo",
        "mejor no", "ni hablar"
    };

    public AiResponse? PendingAction => _pendingAction;
    public bool IsWaitingForClarification => _waitingForClarification;
    public bool IsWaitingForConfirmation => _waitingForConfirmation;

    public void SetPendingAction(AiResponse response)
    {
        _pendingAction = response;
        _waitingForConfirmation = true;
        _waitingForClarification = false;
    }

    public void SetWaitingForClarification(string question)
    {
        _waitingForClarification = true;
        _waitingForConfirmation = false;
    }

    public AiResponse? ConsumePendingAction()
    {
        var action = _pendingAction;
        ClearPendingState();
        return action;
    }

    public void ClearPendingState()
    {
        _pendingAction = null;
        _waitingForClarification = false;
        _waitingForConfirmation = false;
    }

    public bool IsAffirmativeResponse(string userMessage)
    {
        var trimmed = userMessage.Trim().TrimEnd('.', '!', '?');
        return AffirmativeWords.Contains(trimmed);
    }

    public bool IsNegativeResponse(string userMessage)
    {
        var trimmed = userMessage.Trim().TrimEnd('.', '!', '?');
        return NegativeWords.Contains(trimmed);
    }
}
