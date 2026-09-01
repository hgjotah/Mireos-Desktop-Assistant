using DesktopAssistant.Core.Models;
using DesktopAssistant.Core.Enums;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.AI;

/// <summary>
/// Parses and validates AI responses, with repair strategies for malformed JSON.
/// </summary>
public sealed class ResponseParser
{
    private readonly ILogger<ResponseParser> _logger;

    public ResponseParser(ILogger<ResponseParser> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Parses the raw AI response text into a structured AiResponse.
    /// Applies multiple fallback strategies if JSON is malformed.
    /// </summary>
    public AiResponse Parse(string rawResponse)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            _logger.LogWarning("Respuesta de IA vacía recibida");
            return CreateFallbackChatResponse("No he podido procesar mi respuesta. ¿Puedes repetir?");
        }

        var result = JsonHelper.SafeDeserialize<AiResponse>(rawResponse);

        if (result.IsSuccess && result.Value is not null)
        {
            var response = result.Value;
            Validate(response);
            _logger.LogDebug("Respuesta IA parseada: mode={Mode}, intent={Intent}, confidence={Confidence}",
                response.Mode, response.Intent, response.Confidence);
            return response;
        }

        _logger.LogWarning("Fallo al parsear respuesta IA: {Error}. Intentando extracción de texto.", result.Error);

        // Last resort: treat entire response as chat text
        return CreateFallbackChatResponse(ExtractReadableText(rawResponse));
    }

    /// <summary>
    /// Validates and corrects inconsistencies in a parsed response.
    /// </summary>
    private void Validate(AiResponse response)
    {
        // Ensure assistant message is never empty
        if (string.IsNullOrWhiteSpace(response.AssistantMessage))
        {
            response.AssistantMessage = response.ClarificationQuestion ?? "Entendido.";
        }

        // Ensure destructive actions require confirmation
        if (RequiresSafetyConfirmation(response) && !response.RequiresConfirmation)
        {
            _logger.LogInformation("Forzando confirmación para acción destructiva: {Intent}", response.Intent);
            response.RequiresConfirmation = true;
        }

        // Ensure mode-intent consistency
        if (response.Mode == ResponseMode.Chat && response.Intent != IntentType.GeneralChat)
        {
            response.Intent = IntentType.GeneralChat;
        }

        if (response.Mode == ResponseMode.Action && response.Intent == IntentType.GeneralChat)
        {
            response.Mode = ResponseMode.Chat;
        }

        // Clamp confidence
        response.Confidence = Math.Clamp(response.Confidence, 0.0, 1.0);
    }

    private static bool RequiresSafetyConfirmation(AiResponse response) => response.Intent switch
    {
        IntentType.DeleteFile => true,
        IntentType.MoveFile => true,
        IntentType.OrganizePhotosByDate => true,
        IntentType.OrganizeDownloads => true,
        IntentType.CleanDesktopByType => true,
        IntentType.EmptyRecycleBin => true,
        IntentType.SystemPower when response.Parameters.PowerAction?.Equals("shutdown", StringComparison.OrdinalIgnoreCase) == true => true,
        IntentType.SystemPower when response.Parameters.PowerAction?.Equals("restart", StringComparison.OrdinalIgnoreCase) == true => true,
        _ => false
    };

    private static AiResponse CreateFallbackChatResponse(string message) => new()
    {
        Mode = ResponseMode.Chat,
        Intent = IntentType.GeneralChat,
        Confidence = 0.5,
        AssistantMessage = message,
        AvatarReaction = AvatarState.Idle
    };

    private static string ExtractReadableText(string raw)
    {
        // Strip JSON artifacts and return human-readable text
        var cleaned = raw.Trim();
        if (cleaned.StartsWith('{') || cleaned.StartsWith('['))
        {
            // Try to extract assistant_message from partial JSON
            var msgIndex = cleaned.IndexOf("\"assistant_message\"", StringComparison.OrdinalIgnoreCase);
            if (msgIndex >= 0)
            {
                var colonIndex = cleaned.IndexOf(':', msgIndex);
                if (colonIndex >= 0)
                {
                    var quoteStart = cleaned.IndexOf('"', colonIndex + 1);
                    if (quoteStart >= 0)
                    {
                        var quoteEnd = cleaned.IndexOf('"', quoteStart + 1);
                        if (quoteEnd > quoteStart)
                        {
                            return cleaned[(quoteStart + 1)..quoteEnd];
                        }
                    }
                }
            }
        }
        return cleaned.Length > 500 ? cleaned[..500] + "..." : cleaned;
    }
}
