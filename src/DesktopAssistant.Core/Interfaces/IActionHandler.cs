using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Handles the execution of a specific type of system action.
/// </summary>
public interface IActionHandler
{
    IntentType HandledIntent { get; }
    string DisplayName { get; }

    /// <summary>
    /// Validates whether the action can be executed with the given AI response.
    /// </summary>
    Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes the action. Should only be called after successful validation.
    /// </summary>
    Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a human-readable preview of what this action will do.
    /// </summary>
    string GeneratePreview(AiResponse response);
}
