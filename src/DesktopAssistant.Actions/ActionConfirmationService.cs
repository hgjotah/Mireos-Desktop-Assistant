using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Actions;

/// <summary>
/// Manages action confirmation flow.
/// </summary>
public sealed class ActionConfirmationService
{
    private AiResponse? _pendingConfirmation;
    private string? _confirmationMessage;

    public bool HasPendingConfirmation => _pendingConfirmation is not null;
    public string? ConfirmationMessage => _confirmationMessage;

    public void RequestConfirmation(AiResponse response, string message)
    {
        _pendingConfirmation = response;
        _confirmationMessage = message;
    }

    public AiResponse? ConsumeConfirmation()
    {
        var response = _pendingConfirmation;
        _pendingConfirmation = null;
        _confirmationMessage = null;
        return response;
    }

    public void ClearConfirmation()
    {
        _pendingConfirmation = null;
        _confirmationMessage = null;
    }
}
