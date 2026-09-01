using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.AI;

/// <summary>
/// Main AI service implementation. Orchestrates conversation memory,
/// prompt building, API calls, and response parsing.
/// </summary>
public sealed class AiService : IAiService
{
    private readonly OpenRouterClient _client;
    private readonly ResponseParser _parser;
    private readonly ConversationMemory _memory;
    private readonly ILogger<AiService> _logger;

    public AiService(
        OpenRouterClient client,
        ResponseParser parser,
        IOptions<AiSettings> settings,
        ILogger<AiService> logger)
    {
        _client = client;
        _parser = parser;
        _memory = new ConversationMemory(settings.Value.MaxConversationHistory);
        _logger = logger;
    }

    public async Task<AiResponse> ProcessMessageAsync(string userMessage, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Procesando mensaje del usuario: {MessagePreview}",
            userMessage.Length > 80 ? userMessage[..80] + "..." : userMessage);

        try
        {
            var systemPrompt = PromptBuilder.BuildSystemPrompt();
            var messages = _memory.BuildRequestMessages(systemPrompt, userMessage);

            var rawResponse = await _client.SendChatCompletionAsync(messages, cancellationToken);

            var response = _parser.Parse(rawResponse);

            // Update memory with the exchange
            _memory.AddUserMessage(userMessage);
            _memory.AddAssistantMessage(response.AssistantMessage);

            _logger.LogInformation("Respuesta IA: mode={Mode}, intent={Intent}", response.Mode, response.Intent);

            return response;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Procesamiento de mensaje cancelado");
            throw;
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("OpenRouter no está configurado", StringComparison.Ordinal))
        {
            _logger.LogWarning("OpenRouter no está configurado");
            return new AiResponse
            {
                Mode = ResponseMode.Chat,
                Intent = IntentType.GeneralChat,
                Confidence = 1.0,
                AssistantMessage = "Me falta la clave de OpenRouter. Ejecuta scripts\\configure-openrouter.ps1, reinicia Mireos y vuelve a intentarlo.",
                AvatarReaction = AvatarState.Alert
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar mensaje con IA");
            return new AiResponse
            {
                Mode = ResponseMode.Chat,
                Intent = IntentType.GeneralChat,
                Confidence = 0.0,
                AssistantMessage = "Lo siento, he tenido un problema al procesar tu mensaje. ¿Puedes intentarlo de nuevo?",
                AvatarReaction = AvatarState.Alert
            };
        }
    }

    public async Task<AiResponse> GenerateProactiveSuggestionAsync(
        ProactiveSuggestion suggestion,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generando sugerencia proactiva: {Title}", suggestion.Title);

        try
        {
            var systemPrompt = PromptBuilder.BuildSystemPrompt();
            var proactivePrompt = PromptBuilder.BuildProactiveSuggestionPrompt(suggestion.Message);
            var messages = _memory.BuildProactiveMessages(systemPrompt, proactivePrompt);

            var rawResponse = await _client.SendChatCompletionAsync(messages, cancellationToken);
            var response = _parser.Parse(rawResponse);

            // Ensure it's marked as proactive
            if (response.Mode != ResponseMode.ProactiveSuggestion)
            {
                response.Mode = ResponseMode.ProactiveSuggestion;
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando sugerencia proactiva");
            return new AiResponse
            {
                Mode = ResponseMode.ProactiveSuggestion,
                Intent = IntentType.GeneralChat,
                AssistantMessage = suggestion.Message,
                AvatarReaction = AvatarState.Alert
            };
        }
    }

    public void AddSystemContext(string context)
    {
        _memory.AddSystemMessage(context);
        _logger.LogDebug("Contexto de sistema añadido a la memoria");
    }

    public void ClearMemory()
    {
        _memory.Clear();
        _logger.LogInformation("Memoria conversacional limpiada");
    }
}
