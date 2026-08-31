using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Shared.Helpers;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Proactive.Rules;

public sealed class UnorganizedImagesRule : IProactiveRule
{
    private readonly int _threshold;

    public string RuleId => "unorganized_images";
    public string Description => "Detecta imágenes sin organizar";

    public UnorganizedImagesRule(IOptions<ProactiveSettings> settings)
    {
        _threshold = settings.Value.UnorganizedImageThreshold;
    }

    public ProactiveSuggestion? Evaluate(string targetPath)
    {
        if (!Directory.Exists(targetPath)) return null;

        var imageCount = Directory.GetFiles(targetPath)
            .Count(f => FileExtensions.IsImage(f));

        if (imageCount < _threshold) return null;

        return new ProactiveSuggestion
        {
            RuleId = RuleId,
            Title = "Imágenes sin organizar",
            Message = $"He encontrado {imageCount} imágenes sin organizar en '{Path.GetFileName(targetPath)}'. ¿Quieres que las ordene por fecha en subcarpetas?",
            TargetPath = targetPath,
            FileCount = imageCount,
            Severity = ProactiveSeverity.Suggestion
        };
    }
}
