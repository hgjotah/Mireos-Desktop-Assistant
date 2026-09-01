using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Contract for AI service integration. Supports both conversational
/// and structured interpretation modes.
/// </summary>
public interface IAiService
{
    /// <summary>
    /// Sends a user message and returns a structured AI response.
    /// </summary>
    Task<AiResponse> ProcessMessageAsync(string userMessage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a proactive suggestion based on system observations.
    /// </summary>
    Task<AiResponse> GenerateProactiveSuggestionAsync(ProactiveSuggestion suggestion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a system-level context message to the conversation history.
    /// </summary>
    void AddSystemContext(string context);

    /// <summary>
    /// Clears conversation memory.
    /// </summary>
    void ClearMemory();
}
