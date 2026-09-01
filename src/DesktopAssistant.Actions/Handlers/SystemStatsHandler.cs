using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace DesktopAssistant.Actions.Handlers;

public sealed class SystemStatsHandler : IActionHandler
{
    private readonly ILogger<SystemStatsHandler> _logger;

    public IntentType HandledIntent => IntentType.GetSystemStats;
    public string DisplayName => "Estadísticas del Sistema";

    public SystemStatsHandler(ILogger<SystemStatsHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(ActionValidationResult.Valid("Obteniendo carga de CPU y memoria disponible.", requiresConfirmation: false));
    }

    public async Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        try
        {
            using var cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            using var ramCounter = new PerformanceCounter("Memory", "Available MBytes");

            cpuCounter.NextValue();
            await Task.Delay(500, cancellationToken); 
            float cpuUsage = cpuCounter.NextValue();
            float ramAvailable = ramCounter.NextValue();

            string resultMsg = $"CPU: {cpuUsage:F1}% | RAM Libre: {ramAvailable / 1024:F2} GB";
            return ActionExecutionResult.Succeeded(resultMsg, IntentType.GetSystemStats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo estadísticas");
            return ActionExecutionResult.Failed(ex.Message, IntentType.GetSystemStats, ex);
        }
    }

    public string GeneratePreview(AiResponse response) => "Consultando uso de recursos...";
}
