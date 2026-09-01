using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;

namespace DesktopAssistant.Actions.Handlers;

public sealed class ChangeVolumeHandler : IActionHandler
{
    private readonly ILogger<ChangeVolumeHandler> _logger;

    public IntentType HandledIntent => IntentType.ChangeVolume;
    public string DisplayName => "Ajustar Volumen";

    public ChangeVolumeHandler(ILogger<ChangeVolumeHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var volume = response.Parameters?.VolumeLevel;
        if (volume == null)
            return Task.FromResult(ActionValidationResult.Invalid("No se especificó el nivel de volumen."));
        if (volume is < 0 or > 100)
            return Task.FromResult(ActionValidationResult.Invalid("El volumen debe estar entre 0 y 100."));

        return Task.FromResult(ActionValidationResult.Valid($"Se ajustará el volumen al {volume}%.", false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var volume = response.Parameters?.VolumeLevel ?? 50;
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            device.AudioEndpointVolume.MasterVolumeLevelScalar = volume / 100f;

            return Task.FromResult(ActionExecutionResult.Succeeded($"Volumen ajustado al {volume}%.", IntentType.ChangeVolume));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ajustando volumen");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.ChangeVolume, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => $"Ajustando volumen a {response.Parameters?.VolumeLevel}%";
}
