using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Linq;

namespace DesktopAssistant.Actions.Handlers;

/// <summary>
/// Handles file and directory deletion with safety checks.
/// </summary>
public sealed class DeleteFileHandler : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ILogger<DeleteFileHandler> _logger;

    public IntentType HandledIntent => IntentType.DeleteFile;
    public string DisplayName => "Eliminar archivo";

    public DeleteFileHandler(ISecurityValidator security, ILogger<DeleteFileHandler> logger)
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
                "No se ha especificado qué archivo eliminar."));
        }

        var path = PathHelper.NormalizePath(entity.Path);

        var (isSafe, reason) = _security.ValidateDeleteOperation(path);
        if (!isSafe)
        {
            return Task.FromResult(ActionValidationResult.Invalid(reason));
        }

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                $"El archivo o carpeta no existe: {path}"));
        }

        bool isDir = Directory.Exists(path);
        var size = isDir ? "" : $" ({new FileInfo(path).Length / 1024} KB)";
        var preview = $"Eliminar {(isDir ? "la carpeta" : "el archivo")} '{Path.GetFileName(path)}'{size}";

        return Task.FromResult(ActionValidationResult.Valid(
            preview,
            requiresConfirmation: true,
            confirmMessage: $"¿Estás seguro de que quieres eliminar {(isDir ? "la carpeta" : "el archivo")} '{Path.GetFileName(path)}'? Esta acción no se puede deshacer."));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var entity = response.TargetEntities.First();
        var path = PathHelper.NormalizePath(entity.Path!);

        try
        {
            var isDirectory = Directory.Exists(path);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            else if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                return Task.FromResult(ActionExecutionResult.Failed(
                    "El archivo o carpeta ya no existe.", IntentType.DeleteFile));
            }

            _logger.LogInformation("Eliminado: {Path}", path);
            return Task.FromResult(ActionExecutionResult.Succeeded(
                $"{(isDirectory ? "Carpeta" : "Archivo")} '{Path.GetFileName(path)}' eliminado correctamente.",
                IntentType.DeleteFile));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar: {Path}", path);
            return Task.FromResult(ActionExecutionResult.Failed(
                $"Error al eliminar: {ex.Message}", IntentType.DeleteFile, ex));
        }
    }

    public string GeneratePreview(AiResponse response)
    {
        var entity = response.TargetEntities.FirstOrDefault();
        return $"Eliminar '{entity?.DisplayName ?? entity?.Path ?? "?"}'";
    }
}
