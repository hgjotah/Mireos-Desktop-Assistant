using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Dispatches validated AI responses to the appropriate action handler.
/// Manages the validate → confirm → execute pipeline.
/// </summary>
public interface IActionDispatcher
{
    Task<ActionExecutionResult> DispatchAsync(AiResponse response, CancellationToken cancellationToken = default);
    Task<ActionValidationResult> PreviewAsync(AiResponse response, CancellationToken cancellationToken = default);
}
