using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace DesktopAssistant.Actions.Handlers;

public sealed class LockWorkstationHandler : IActionHandler
{
    private readonly ILogger<LockWorkstationHandler> _logger;

    public IntentType HandledIntent => IntentType.LockPC;
    public string DisplayName => "Bloquear PC";

    [DllImport("user32.dll")]
    private static extern bool LockWorkStation();

    public LockWorkstationHandler(ILogger<LockWorkstationHandler> logger)
    {
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(ActionValidationResult.Valid("Se bloqueará la sesión actual.", requiresConfirmation: false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        try
        {
            if (LockWorkStation())
            {
                return Task.FromResult(ActionExecutionResult.Succeeded("Equipo bloqueado.", IntentType.LockPC));
            }
            return Task.FromResult(ActionExecutionResult.Failed("No se pudo bloquear el equipo.", IntentType.LockPC));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bloqueando equipo");
            return Task.FromResult(ActionExecutionResult.Failed(ex.Message, IntentType.LockPC, ex));
        }
    }

    public string GeneratePreview(AiResponse response) => "Bloqueando el equipo...";
}
