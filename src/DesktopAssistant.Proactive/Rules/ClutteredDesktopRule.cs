using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Models;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Proactive.Rules;

public sealed class ClutteredDesktopRule : IProactiveRule
{
    private readonly int _threshold;

    public string RuleId => "cluttered_desktop";
    public string Description => "Detecta escritorio saturado de archivos";

    public ClutteredDesktopRule(IOptions<ProactiveSettings> settings)
    {
        _threshold = settings.Value.DesktopFileThreshold;
    }

    public ProactiveSuggestion? Evaluate(string targetPath)
    {
        if (!Directory.Exists(targetPath)) return null;

        var fileCount = Directory.GetFiles(targetPath).Length;
        if (fileCount < _threshold) return null;

        return new ProactiveSuggestion
        {
            RuleId = RuleId,
            Title = "Escritorio con muchos archivos",
            Message = $"He detectado {fileCount} archivos en tu escritorio. ¿Quieres que los organice agrupando capturas, documentos e imágenes en carpetas?",
            TargetPath = targetPath,
            FileCount = fileCount,
            Severity = ProactiveSeverity.Suggestion
        };
    }
}
