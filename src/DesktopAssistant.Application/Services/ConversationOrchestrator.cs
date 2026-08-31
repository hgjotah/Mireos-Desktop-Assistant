using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Application.Services;

/// <summary>
/// Main orchestrator for the conversation flow.
/// Routes user messages through: AI → parse → action/chat/clarification → avatar → response.
/// Handles confirmation and clarification states.
/// </summary>
public sealed class ConversationOrchestrator
{
    private readonly IAiService _aiService;
    private readonly IActionDispatcher _actionDispatcher;
    private readonly IConversationManager _conversationManager;
    private readonly AvatarReactionService _avatarReaction;
    private readonly ILogger<ConversationOrchestrator> _logger;

    public ConversationOrchestrator(
        IAiService aiService,
        IActionDispatcher actionDispatcher,
        IConversationManager conversationManager,
        AvatarReactionService avatarReaction,
        ILogger<ConversationOrchestrator> logger)
    {
        _aiService = aiService;
        _actionDispatcher = actionDispatcher;
        _conversationManager = conversationManager;
        _avatarReaction = avatarReaction;
        _logger = logger;
    }

    /// <summary>
    /// Processes a user message through the full conversation pipeline.
    /// Returns a ChatMessage to display.
    /// </summary>
    public async Task<ChatMessage> ProcessUserMessageAsync(string userMessage, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Procesando mensaje del usuario");

        // Check if user is responding to a pending confirmation
        if (_conversationManager.IsWaitingForConfirmation)
        {
            return await HandleConfirmationResponseAsync(userMessage, cancellationToken);
        }

        // Signal avatar that we're thinking
        _avatarReaction.SignalThinking();

        try
        {
            // Get AI response
            var aiResponse = await _aiService.ProcessMessageAsync(userMessage, cancellationToken);

            // Route based on mode
            return aiResponse.Mode switch
            {
                ResponseMode.Chat => HandleChatResponse(aiResponse),
                ResponseMode.Action => await HandleActionResponseAsync(aiResponse, cancellationToken),
                ResponseMode.Clarification => HandleClarificationResponse(aiResponse),
                ResponseMode.ProactiveSuggestion => HandleProactiveSuggestion(aiResponse),
                _ => HandleChatResponse(aiResponse)
            };
        }
        catch (OperationCanceledException)
        {
            _avatarReaction.SignalIdle();
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en flujo conversacional");
            _avatarReaction.SignalIdle();
            return ChatMessage.FromAssistant("Lo siento, he tenido un problema. ¿Puedes repetir?");
        }
    }

    /// <summary>
    /// Processes a proactive suggestion from the monitoring engine.
    /// </summary>
    public async Task<ChatMessage> ProcessProactiveSuggestionAsync(
        ProactiveSuggestion suggestion,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Procesando sugerencia proactiva: {Title}", suggestion.Title);

        try
        {
            var aiResponse = await _aiService.GenerateProactiveSuggestionAsync(suggestion, cancellationToken);
            _avatarReaction.ReactToResponse(aiResponse);

            return new ChatMessage
            {
                Content = aiResponse.AssistantMessage,
                Sender = MessageSender.Assistant,
                Type = MessageType.ProactiveSuggestion
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando sugerencia proactiva");
            _avatarReaction.SignalIdle();

            // Fall back to the raw suggestion message
            return new ChatMessage
            {
                Content = suggestion.Message,
                Sender = MessageSender.Assistant,
                Type = MessageType.ProactiveSuggestion
            };
        }
    }

    private ChatMessage HandleChatResponse(AiResponse response)
    {
        _avatarReaction.ReactToResponse(response);
        return ChatMessage.FromAssistant(response.AssistantMessage);
    }

    private async Task<ChatMessage> HandleActionResponseAsync(AiResponse response, CancellationToken ct)
    {
        // Check if action has unresolved entities
        if (response.HasUnresolvedEntities)
        {
            _avatarReaction.ReactToResponse(response);
            _conversationManager.SetWaitingForClarification(response.ClarificationQuestion ?? "");
            return ChatMessage.FromAssistant(
                response.ClarificationQuestion ?? response.AssistantMessage);
        }

        // The handler is the source of truth for validation and confirmation.
        // Never rely only on an AI-provided safety flag.
        var preview = await _actionDispatcher.PreviewAsync(response, ct);
        if (!preview.IsValid)
        {
            _avatarReaction.SignalIdle();
            return new ChatMessage
            {
                Content = preview.ErrorMessage ?? "No puedo ejecutar esa acción con esos datos.",
                Sender = MessageSender.Assistant,
                Type = MessageType.Error
            };
        }

        if (response.RequiresConfirmation || preview.RequiresConfirmation)
        {
            _conversationManager.SetPendingAction(response);
            _avatarReaction.ReactToResponse(response);

            var confirmMsg = preview.ConfirmationMessage ?? response.AssistantMessage;

            return ChatMessage.ConfirmationRequest(confirmMsg, response.Intent.ToString());
        }

        // Execute directly (non-destructive actions)
        return await ExecuteActionAsync(response, ct);
    }

    private ChatMessage HandleClarificationResponse(AiResponse response)
    {
        _avatarReaction.ReactToResponse(response);
        _conversationManager.SetWaitingForClarification(response.ClarificationQuestion ?? "");
        return ChatMessage.FromAssistant(
            response.ClarificationQuestion ?? response.AssistantMessage);
    }

    private ChatMessage HandleProactiveSuggestion(AiResponse response)
    {
        _avatarReaction.ReactToResponse(response);
        return new ChatMessage
        {
            Content = response.AssistantMessage,
            Sender = MessageSender.Assistant,
            Type = MessageType.ProactiveSuggestion
        };
    }

    private async Task<ChatMessage> HandleConfirmationResponseAsync(string userMessage, CancellationToken ct)
    {
        if (_conversationManager.IsAffirmativeResponse(userMessage))
        {
            var pendingAction = _conversationManager.ConsumePendingAction();
            if (pendingAction is not null)
            {
                return await ExecuteActionAsync(pendingAction, ct);
            }
            return ChatMessage.FromAssistant("No hay ninguna acción pendiente.");
        }
        else if (_conversationManager.IsNegativeResponse(userMessage))
        {
            _conversationManager.ClearPendingState();
            _avatarReaction.SignalIdle();
            return ChatMessage.FromAssistant("De acuerdo, acción cancelada. ¿En qué más puedo ayudarte?");
        }
        else
        {
            // User didn't clearly confirm or deny - re-ask
            return ChatMessage.FromAssistant(
                "Necesito que confirmes: ¿quieres que ejecute la acción? (sí/no)");
        }
    }

    private async Task<ChatMessage> ExecuteActionAsync(AiResponse response, CancellationToken ct)
    {
        _conversationManager.ClearPendingState();
        _avatarReaction.SignalThinking();

        var result = await _actionDispatcher.DispatchAsync(response, ct);

        _avatarReaction.ReactToAction(result);

        _aiService.AddSystemContext(
            $"Resultado de la acción {result.ActionType}: {(result.Success ? "éxito" : "error")} - {result.Message}");

        return new ChatMessage
        {
            Content = result.Message,
            Sender = MessageSender.Assistant,
            Type = result.Success ? MessageType.ActionResult : MessageType.Error
        };
    }
}
