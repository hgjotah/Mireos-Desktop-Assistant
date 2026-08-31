using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace DesktopAssistant.Actions.Handlers;

public sealed class MediaControlHandler : IActionHandler
{
    private readonly ILogger<MediaControlHandler> _logger;

    public IntentType HandledIntent => IntentType.MediaControl;
    public string DisplayName => "Control Multimedia";

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

    private const byte VK_MEDIA_NEXT_TRACK = 0xB0;
    private const byte VK_MEDIA_PREV_TRACK = 0xB1;
    private const byte VK_MEDIA_STOP = 0xB2;
    private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    public MediaControlHandler(ILogger<MediaControlHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var action = response.Parameters?.MediaAction?.ToLower();
        if (string.IsNullOrEmpty(action))
            return Task.FromResult(ActionValidationResult.Invalid("No se especificó la acción multimedia (play, pause, next, etc.)."));
        if (action is not ("play" or "pause" or "play/pause" or "next" or "prev" or "stop"))
            return Task.FromResult(ActionValidationResult.Invalid($"Acción multimedia no reconocida: {action}."));

        return Task.FromResult(ActionValidationResult.Valid($"Se ejecutará comando media: {action}", false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var action = response.Parameters?.MediaAction?.ToLower() ?? "play";
        byte key = action switch
        {
            "next" => VK_MEDIA_NEXT_TRACK,
            "prev" => VK_MEDIA_PREV_TRACK,
            "stop" => VK_MEDIA_STOP,
            "play" or "pause" or "play/pause" => VK_MEDIA_PLAY_PAUSE,
            _ => VK_MEDIA_PLAY_PAUSE
        };

        try
        {
            keybd_event(key, 0, 0, 0);
            keybd_event(key, 0, KEYEVENTF_KEYUP, 0);
            return Task.FromResult(ActionExecutionResult.Succeeded($"Comando {action} enviado.", IntentType.MediaControl));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en control multimedia");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.MediaControl, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => $"Ejecutando control media: {response.Parameters?.MediaAction}";
}
