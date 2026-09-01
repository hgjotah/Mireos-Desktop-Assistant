using DesktopAssistant.Core.Enums;

namespace DesktopAssistant.Core.Models;

/// <summary>
/// Result of an action execution with detailed outcome information.
/// </summary>
public sealed class ActionExecutionResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public string? DetailedSummary { get; init; }
    public IntentType ActionType { get; init; }
    public int AffectedItemCount { get; init; }
    public List<string> AffectedPaths { get; init; } = new();
    public AvatarState SuggestedAvatarReaction { get; init; } = AvatarState.Idle;
    public Exception? Exception { get; init; }

    public static ActionExecutionResult Succeeded(string message, IntentType actionType, int affectedCount = 1) => new()
    {
        Success = true,
        Message = message,
        ActionType = actionType,
        AffectedItemCount = affectedCount,
        SuggestedAvatarReaction = AvatarState.Happy
    };

    public static ActionExecutionResult Failed(string message, IntentType actionType, Exception? ex = null) => new()
    {
        Success = false,
        Message = message,
        ActionType = actionType,
        Exception = ex,
        SuggestedAvatarReaction = AvatarState.Alert
    };
}

/// <summary>
/// Validation outcome before executing an action.
/// </summary>
public sealed class ActionValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public List<string> Warnings { get; init; } = new();
    public bool RequiresConfirmation { get; init; }
    public string? ConfirmationMessage { get; init; }
    public string? PreviewSummary { get; init; }

    public static ActionValidationResult Valid() => new() { IsValid = true };

    public static ActionValidationResult Valid(string preview, bool requiresConfirmation = false, string? confirmMessage = null) => new()
    {
        IsValid = true,
        PreviewSummary = preview,
        RequiresConfirmation = requiresConfirmation,
        ConfirmationMessage = confirmMessage
    };

    public static ActionValidationResult Invalid(string error) => new()
    {
        IsValid = false,
        ErrorMessage = error
    };
}
