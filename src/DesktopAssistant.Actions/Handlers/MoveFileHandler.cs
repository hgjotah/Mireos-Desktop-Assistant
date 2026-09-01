using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Linq;

namespace DesktopAssistant.Actions.Handlers;

/// <summary>
/// Handles moving files between locations with validation and conflict resolution.
/// </summary>
public sealed class MoveFileHandler : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ILogger<MoveFileHandler> _logger;

    public IntentType HandledIntent => IntentType.MoveFile;
    public string DisplayName => "Mover archivo";

    public MoveFileHandler(ISecurityValidator security, ILogger<MoveFileHandler> logger)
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
                "No se ha especificado qué archivo mover."));
        }

        var destinationPath = response.Parameters.DestinationPath;
        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                "No se ha especificado el destino."));
        }

        var sourcePath = PathHelper.NormalizePath(entity.Path);
        destinationPath = PathHelper.NormalizePath(destinationPath);

        var (isSafe, reason) = _security.ValidateMoveOperation(sourcePath, destinationPath);
        if (!isSafe)
        {
            return Task.FromResult(ActionValidationResult.Invalid(reason));
        }

        if (!File.Exists(sourcePath) && !Directory.Exists(sourcePath))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                $"El origen no existe: {sourcePath}"));
        }

        var preview = $"Mover '{Path.GetFileName(sourcePath)}' → '{destinationPath}'";
        return Task.FromResult(ActionValidationResult.Valid(
            preview,
            requiresConfirmation: true,
            confirmMessage: $"¿Confirmas mover '{Path.GetFileName(sourcePath)}' a '{destinationPath}'?"));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var entity = response.TargetEntities.First();
        var sourcePath = PathHelper.NormalizePath(entity.Path!);
        var destinationPath = PathHelper.NormalizePath(response.Parameters.DestinationPath!);

        try
        {
            // Ensure destination directory exists
            var destDir = File.Exists(sourcePath)
                ? (Directory.Exists(destinationPath) ? destinationPath : Path.GetDirectoryName(destinationPath)!)
                : destinationPath;

            if (!Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
                _logger.LogInformation("Directorio destino creado: {Path}", destDir);
            }

            if (File.Exists(sourcePath))
            {
                var finalDest = Directory.Exists(destinationPath)
                    ? Path.Combine(destinationPath, Path.GetFileName(sourcePath))
                    : destinationPath;

                finalDest = PathHelper.GetUniqueFileName(finalDest);
                File.Move(sourcePath, finalDest);
                _logger.LogInformation("Archivo movido: {Source} → {Dest}", sourcePath, finalDest);

                return Task.FromResult(ActionExecutionResult.Succeeded(
                    $"Archivo '{Path.GetFileName(sourcePath)}' movido correctamente a '{Path.GetDirectoryName(finalDest)}'.",
                    IntentType.MoveFile));
            }
            else if (Directory.Exists(sourcePath))
            {
                var dirName = new DirectoryInfo(sourcePath).Name;
                var finalDest = PathHelper.GetUniqueDirectoryName(Path.Combine(destinationPath, dirName));
                Directory.Move(sourcePath, finalDest);
                _logger.LogInformation("Carpeta movida: {Source} → {Dest}", sourcePath, finalDest);

                return Task.FromResult(ActionExecutionResult.Succeeded(
                    $"Carpeta '{dirName}' movida correctamente a '{finalDest}'.",
                    IntentType.MoveFile));
            }

            return Task.FromResult(ActionExecutionResult.Failed(
                "El origen no existe.", IntentType.MoveFile));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al mover: {Source} → {Dest}", sourcePath, destinationPath);
            return Task.FromResult(ActionExecutionResult.Failed(
                $"Error al mover: {ex.Message}", IntentType.MoveFile, ex));
        }
    }

    public string GeneratePreview(AiResponse response)
    {
        var entity = response.TargetEntities.FirstOrDefault();
        var dest = response.Parameters.DestinationPath ?? "?";
        return $"Mover '{entity?.DisplayName ?? entity?.Path ?? "?"}' → '{dest}'";
    }
}
