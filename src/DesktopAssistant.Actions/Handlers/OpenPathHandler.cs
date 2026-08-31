using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DesktopAssistant.Actions.Handlers;

/// <summary>
/// Opens a file or folder in Windows Explorer.
/// </summary>
public sealed class OpenPathHandler : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ILogger<OpenPathHandler> _logger;

    public IntentType HandledIntent => IntentType.OpenPath;
    public string DisplayName => "Abrir ubicación";

    public OpenPathHandler(ISecurityValidator security, ILogger<OpenPathHandler> logger)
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
                "No se ha especificado qué ubicación abrir."));
        }

        var path = PathHelper.NormalizePath(entity.Path);

        var (isSafe, reason) = _security.ValidatePath(path);
        if (!isSafe)
        {
            return Task.FromResult(ActionValidationResult.Invalid(reason));
        }

        // We don't necessarily need the path to exist to "open" it (explorer might show an error)
        // but it's better to check.
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return Task.FromResult(ActionValidationResult.Invalid(
                $"La ubicación no existe: {path}"));
        }

        return Task.FromResult(ActionValidationResult.Valid(
            $"Se abrirá: {path}",
            requiresConfirmation: false));
    }

    public Task<ActionExecutionResult> ExecuteAsync(AiResponse response, CancellationToken cancellationToken = default)
    {
        var entity = response.TargetEntities.First();
        var path = PathHelper.NormalizePath(entity.Path!);

        try
        {
            var argument = Directory.Exists(path) ? path : $"/select,\"{path}\"";
            
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = argument,
                UseShellExecute = true
            });

            _logger.LogInformation("Abierto en Explorer: {Path}", path);
            return Task.FromResult(ActionExecutionResult.Succeeded(
                $"Abierto: {Path.GetFileName(path)}",
                IntentType.OpenPath));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al abrir en Explorer: {Path}", path);
            return Task.FromResult(ActionExecutionResult.Failed(
                $"No pude abrir la ubicación: {ex.Message}", IntentType.OpenPath, ex));
        }
    }

    public string GeneratePreview(AiResponse response)
    {
        var entity = response.TargetEntities.FirstOrDefault();
        return $"Abrir '{entity?.Path ?? "?"}'";
    }
}
