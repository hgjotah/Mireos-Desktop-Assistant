using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Actions;

/// <summary>
/// Dispatches AI responses to the appropriate action handler.
/// Manages the validate → execute pipeline.
/// </summary>
public sealed class ActionDispatcher : IActionDispatcher
{
    private readonly IActionRegistry _registry;
    private readonly ILogger<ActionDispatcher> _logger;

    public ActionDispatcher(IActionRegistry registry, ILogger<ActionDispatcher> logger)
    {
        _registry = registry;
        _logger = logger;
    }

    public async Task<ActionExecutionResult> DispatchAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var handler = _registry.GetHandler(response.Intent);

        if (handler is null)
        {
            _logger.LogWarning("No hay handler registrado para el intent: {Intent}", response.Intent);
            return ActionExecutionResult.Failed(
                $"No tengo la capacidad de ejecutar esa acción ({response.Intent}).",
                response.Intent);
        }

        _logger.LogInformation("Despachando acción: {Intent} vía {Handler}", response.Intent, handler.DisplayName);

        // Validate first
        var validation = await handler.ValidateAsync(response, cancellationToken);
        if (!validation.IsValid)
        {
            _logger.LogWarning("Validación fallida para {Intent}: {Error}", response.Intent, validation.ErrorMessage);
            return ActionExecutionResult.Failed(
                validation.ErrorMessage ?? "La validación de la acción falló.",
                response.Intent);
        }

        // Execute
        try
        {
            var result = await handler.ExecuteAsync(response, cancellationToken);
            _logger.LogInformation("Acción {Intent} ejecutada: éxito={Success}, afectados={Count}",
                response.Intent, result.Success, result.AffectedItemCount);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ejecutando acción {Intent}", response.Intent);
            return ActionExecutionResult.Failed(
                $"Error al ejecutar la acción: {ex.Message}",
                response.Intent, ex);
        }
    }

    public async Task<ActionValidationResult> PreviewAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var handler = _registry.GetHandler(response.Intent);

        if (handler is null)
        {
            return ActionValidationResult.Invalid($"No se puede previsualizar: no hay handler para {response.Intent}.");
        }

        return await handler.ValidateAsync(response, cancellationToken);
    }
}
