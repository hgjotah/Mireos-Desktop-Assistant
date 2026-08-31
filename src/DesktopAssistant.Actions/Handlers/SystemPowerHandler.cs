using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace DesktopAssistant.Actions.Handlers;

public sealed class SystemPowerHandler : IActionHandler
{
    private readonly ILogger<SystemPowerHandler> _logger;

    public IntentType HandledIntent => IntentType.SystemPower;
    public string DisplayName => "Control de Energía";

    public SystemPowerHandler(ILogger<SystemPowerHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var action = response.Parameters?.PowerAction?.ToLower();
        if (string.IsNullOrEmpty(action))
            return Task.FromResult(ActionValidationResult.Invalid("No se especificó la acción de energía (shutdown, restart, sleep)."));
        if (action is not ("shutdown" or "restart" or "sleep"))
            return Task.FromResult(ActionValidationResult.Invalid($"Acción de energía no reconocida: {action}."));

        bool needsConfirm = action is "shutdown" or "restart";
        string? confirmMsg = action switch
        {
            "shutdown" => "¿Seguro que quieres apagar el equipo ahora?",
            "restart" => "¿Quieres reiniciar el equipo ahora?",
            _ => null
        };

        return Task.FromResult(ActionValidationResult.Valid(
            $"El equipo se pondrá en modo: {action}", 
            needsConfirm, 
            needsConfirm ? confirmMsg : null));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var action = response.Parameters?.PowerAction?.ToLower();
        try
        {
            switch (action)
            {
                case "shutdown":
                    Process.Start("shutdown", "/s /t 0");
                    break;
                case "restart":
                    Process.Start("shutdown", "/r /t 0");
                    break;
                case "sleep":
                    // Application.SetSuspendState is for WinForms, for WPF we use P/Invoke or shutdown /h
                    Process.Start("rundll32.exe", "powprof.dll,SetSuspendState 0,1,0");
                    break;
                default:
                    return Task.FromResult(ActionExecutionResult.Failed("Acción no reconocida.", IntentType.SystemPower));
            }

            return Task.FromResult(ActionExecutionResult.Succeeded($"Acción {action} iniciada.", IntentType.SystemPower));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en comando de energía");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.SystemPower, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => $"Preparando {response.Parameters?.PowerAction} del sistema...";
}
