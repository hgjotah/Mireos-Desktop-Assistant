using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Linq;

namespace DesktopAssistant.Actions.Handlers;

/// <summary>
/// Organizes images in a folder by date into year/month subfolders.
/// Reads file creation/modification dates as organizational criteria.
/// </summary>
public sealed class OrganizePhotosByDateHandler : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ILogger<OrganizePhotosByDateHandler> _logger;

    public IntentType HandledIntent => IntentType.OrganizePhotosByDate;
    public string DisplayName => "Organizar fotos por fecha";

    public OrganizePhotosByDateHandler(ISecurityValidator security, ILogger<OrganizePhotosByDateHandler> logger)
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
                "No se ha especificado la carpeta de fotos a organizar."));
        }

        var path = PathHelper.NormalizePath(entity.Path);

        var (isSafe, reason) = _security.ValidatePath(path);
        if (!isSafe)
        {
            return Task.FromResult(ActionValidationResult.Invalid(reason));
        }

        if (!Directory.Exists(path))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                $"La carpeta no existe: {path}"));
        }

        var images = Directory.GetFiles(path)
            .Where(f => FileExtensions.IsImage(f))
            .ToList();

        if (images.Count == 0)
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                $"No se encontraron imágenes en: {path}"));
        }

        var preview = $"Se organizarán {images.Count} imágenes de '{path}' en subcarpetas por fecha (año/mes).";
        return Task.FromResult(ActionValidationResult.Valid(
            preview,
            requiresConfirmation: true,
            confirmMessage: $"Se moverán {images.Count} imágenes a subcarpetas por fecha. ¿Confirmas?"));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Execute(response, cancellationToken), cancellationToken);
    }

    private ActionExecutionResult Execute(AiResponse response, CancellationToken cancellationToken)
    {
        var entity = response.TargetEntities.First();
        var sourcePath = PathHelper.NormalizePath(entity.Path!);
        var strategy = response.Parameters.OrganizeStrategy;

        try
        {
            var images = Directory.GetFiles(sourcePath)
                .Where(f => FileExtensions.IsImage(f))
                .ToList();

            int movedCount = 0;
            int errorCount = 0;
            var createdFolders = new HashSet<string>();

            foreach (var imagePath in images)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var fileDate = GetBestDate(imagePath);
                    var subFolder = strategy switch
                    {
                        OrganizeStrategy.YearMonthDay => Path.Combine(
                            fileDate.Year.ToString(),
                            fileDate.Month.ToString("D2"),
                            fileDate.Day.ToString("D2")),
                        OrganizeStrategy.YearMonth or _ => Path.Combine(
                            fileDate.Year.ToString(),
                            fileDate.Month.ToString("D2"))
                    };

                    var destDir = Path.Combine(sourcePath, subFolder);
                    if (!Directory.Exists(destDir))
                    {
                        Directory.CreateDirectory(destDir);
                        createdFolders.Add(destDir);
                    }

                    var destFile = Path.Combine(destDir, Path.GetFileName(imagePath));
                    destFile = PathHelper.GetUniqueFileName(destFile);
                    File.Move(imagePath, destFile);
                    movedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error al mover imagen: {Path}", imagePath);
                    errorCount++;
                }
            }

            var summary = $"Organización completada: {movedCount} imágenes movidas a {createdFolders.Count} carpetas.";
            if (errorCount > 0)
                summary += $" {errorCount} archivos no pudieron moverse.";

            _logger.LogInformation(summary);

            return new ActionExecutionResult
            {
                Success = true,
                Message = summary,
                DetailedSummary = summary,
                ActionType = IntentType.OrganizePhotosByDate,
                AffectedItemCount = movedCount,
                SuggestedAvatarReaction = AvatarState.Happy
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error organizando fotos en: {Path}", sourcePath);
            return ActionExecutionResult.Failed(
                $"Error al organizar las fotos: {ex.Message}",
                IntentType.OrganizePhotosByDate, ex);
        }
    }

    public string GeneratePreview(AiResponse response)
    {
        var entity = response.TargetEntities.FirstOrDefault();
        return $"Organizar imágenes de '{entity?.Path ?? "?"}' en subcarpetas por fecha";
    }

    /// <summary>
    /// Returns the best date for organizing: creation date or last write date, whichever is earlier.
    /// </summary>
    private static DateTime GetBestDate(string filePath)
    {
        var info = new FileInfo(filePath);
        var created = info.CreationTime;
        var modified = info.LastWriteTime;
        return created < modified ? created : modified;
    }
}
