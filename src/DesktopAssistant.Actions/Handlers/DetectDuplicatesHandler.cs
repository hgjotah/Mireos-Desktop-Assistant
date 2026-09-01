using System.IO;
using System.Security.Cryptography;
using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Actions.Handlers;

public sealed class DetectDuplicatesHandler : IActionHandler
{
    private readonly ISecurityValidator _security;
    private readonly ISystemPathService _paths;
    private readonly ILogger<DetectDuplicatesHandler> _logger;

    public DetectDuplicatesHandler(
        ISecurityValidator security,
        ISystemPathService paths,
        ILogger<DetectDuplicatesHandler> logger)
    {
        _security = security;
        _paths = paths;
        _logger = logger;
    }

    public IntentType HandledIntent => IntentType.DetectDuplicates;
    public string DisplayName => "Detectar duplicados";

    public Task<ActionValidationResult> ValidateAsync(
        AiResponse response,
        CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(response);
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult(ActionValidationResult.Invalid("Indica en qué carpeta quieres buscar duplicados."));

        var (isSafe, reason) = _security.ValidatePath(path);
        if (!isSafe)
            return Task.FromResult(ActionValidationResult.Invalid(reason));

        if (!Directory.Exists(path))
            return Task.FromResult(ActionValidationResult.Invalid($"La carpeta no existe: {path}"));

        return Task.FromResult(ActionValidationResult.Valid(
            $"Se analizarán los archivos de '{path}'. No se eliminará nada.",
            requiresConfirmation: false));
    }

    public async Task<ActionExecutionResult> ExecuteAsync(
        AiResponse response,
        CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(response)!;
        try
        {
            var recursive = response.Parameters.Scope?.Equals(
                "recursive", StringComparison.OrdinalIgnoreCase) == true;
            var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var files = Directory.EnumerateFiles(path, "*", option)
                .Select(file => new FileInfo(file))
                .Where(file => file.Length > 0)
                .ToList();

            var candidates = files.GroupBy(file => file.Length).Where(group => group.Count() > 1);
            var duplicates = new List<List<string>>();

            foreach (var sameSize in candidates)
            {
                var hashes = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (var file in sameSize)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await using var stream = file.OpenRead();
                    var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
                    if (!hashes.TryGetValue(hash, out var paths))
                    {
                        paths = new List<string>();
                        hashes[hash] = paths;
                    }
                    paths.Add(file.FullName);
                }

                duplicates.AddRange(hashes.Values.Where(group => group.Count > 1));
            }

            if (duplicates.Count == 0)
                return ActionExecutionResult.Succeeded(
                    $"No he encontrado archivos duplicados en '{path}'.",
                    IntentType.DetectDuplicates,
                    affectedCount: 0);

            var duplicateCopies = duplicates.Sum(group => group.Count - 1);
            var preview = string.Join(Environment.NewLine, duplicates.Take(5).Select((group, index) =>
                $"Grupo {index + 1}: {string.Join(" | ", group.Select(Path.GetFileName))}"));
            var suffix = duplicates.Count > 5 ? $"{Environment.NewLine}…y {duplicates.Count - 5} grupos más." : string.Empty;
            var message = $"He encontrado {duplicates.Count} grupos con {duplicateCopies} copias duplicadas. No he borrado nada.{Environment.NewLine}{preview}{suffix}";

            return new ActionExecutionResult
            {
                Success = true,
                Message = message,
                DetailedSummary = message,
                ActionType = IntentType.DetectDuplicates,
                AffectedItemCount = duplicateCopies,
                AffectedPaths = duplicates.SelectMany(group => group.Skip(1)).ToList(),
                SuggestedAvatarReaction = AvatarState.Happy
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error buscando duplicados en {Path}", path);
            return ActionExecutionResult.Failed(
                $"No pude completar la búsqueda de duplicados: {ex.Message}",
                IntentType.DetectDuplicates,
                ex);
        }
    }

    public string GeneratePreview(AiResponse response) =>
        $"Buscar duplicados en '{ResolvePath(response) ?? "?"}' sin eliminar archivos";

    private string? ResolvePath(AiResponse response)
    {
        var supplied = response.TargetEntities
            .FirstOrDefault(entity => !string.IsNullOrWhiteSpace(entity.Path))?.Path;
        if (string.IsNullOrWhiteSpace(supplied))
            return null;

        var alias = supplied.Trim().Trim('"');
        if (alias.Equals("descargas", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("downloads", StringComparison.OrdinalIgnoreCase))
            return _paths.GetDownloadsPath();
        if (alias.Equals("escritorio", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("desktop", StringComparison.OrdinalIgnoreCase))
            return _paths.GetDesktopPath();
        if (alias.Equals("imágenes", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("imagenes", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("pictures", StringComparison.OrdinalIgnoreCase))
            return _paths.GetPicturesPath();
        if (alias.Equals("documentos", StringComparison.OrdinalIgnoreCase) ||
            alias.Equals("documents", StringComparison.OrdinalIgnoreCase))
            return _paths.GetDocumentsPath();

        return PathHelper.NormalizePath(alias);
    }
}
