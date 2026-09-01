using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Proactive.Rules;

public sealed class AccumulatedDownloadsRule : IProactiveRule
{
    private readonly int _threshold;

    public string RuleId => "accumulated_downloads";
    public string Description => "Detecta descargas acumuladas";

    public AccumulatedDownloadsRule(IOptions<ProactiveSettings> settings)
    {
        _threshold = settings.Value.DownloadsFileThreshold;
    }

    public ProactiveSuggestion? Evaluate(string targetPath)
    {
        if (!Directory.Exists(targetPath)) return null;

        var fileCount = Directory.GetFiles(targetPath).Length;
        if (fileCount < _threshold) return null;

        return new ProactiveSuggestion
        {
            RuleId = RuleId,
            Title = "Descargas acumuladas",
            Message = $"Tu carpeta de Descargas tiene {fileCount} archivos. ¿Quieres que la limpie organizando los archivos por tipo?",
            TargetPath = targetPath,
            FileCount = fileCount,
            Severity = ProactiveSeverity.Suggestion
        };
    }
}
