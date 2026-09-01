using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Linq;

namespace DesktopAssistant.Actions.Handlers;

/// <summary>
/// Handles creation of new directories with security validation.
/// </summary>
public sealed class CreateFolderHandler : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ILogger<CreateFolderHandler> _logger;

    public IntentType HandledIntent => IntentType.CreateFolder;
    public string DisplayName => "Crear carpeta";

    public CreateFolderHandler(ISecurityValidator security, ILogger<CreateFolderHandler> logger)
    {
        _security = security;
        _logger = logger;
    }

    public Task<ActionValidationResult> ValidateAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var entity = response.TargetEntities.FirstOrDefault();
        if (entity is null || string.IsNullOrWhiteSpace(entity.Path))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                "No se especificó la ruta para crear la carpeta."));
        }

        var path = PathHelper.NormalizePath(entity.Path);

        var (isSafe, reason) = _security.ValidatePath(path);
        if (!isSafe)
        {
            return Task.FromResult(ActionValidationResult.Invalid(reason));
        }

        if (Directory.Exists(path))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                "La carpeta ya existe."));
        }

        return Task.FromResult(ActionValidationResult.Valid(
            $"Se creará la carpeta: {path}",
            requiresConfirmation: false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var entity = response.TargetEntities.First();
        var path = PathHelper.NormalizePath(entity.Path!);

        try
        {
            Directory.CreateDirectory(path);
            _logger.LogInformation("Carpeta creada: {Path}", path);

            return Task.FromResult(ActionExecutionResult.Succeeded(
                $"Carpeta '{Path.GetFileName(path)}' creada correctamente.",
                IntentType.CreateFolder));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear carpeta: {Path}", path);
            return Task.FromResult(ActionExecutionResult.Failed(
                $"Error al crear la carpeta: {ex.Message}", IntentType.CreateFolder, ex));
        }
    }

    public string GeneratePreview(AiResponse response)
    {
        var entity = response.TargetEntities.FirstOrDefault();
        return $"Crear carpeta '{entity?.Path ?? "?"}'";
    }
}
