using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Proactive.Rules;

/// <summary>
/// Contract for a proactive monitoring rule.
/// </summary>
public interface IProactiveRule
{
    string RuleId { get; }
    string Description { get; }

    /// <summary>
    /// Evaluates whether this rule triggers a suggestion based on the path.
    /// </summary>
    ProactiveSuggestion? Evaluate(string targetPath);
}
