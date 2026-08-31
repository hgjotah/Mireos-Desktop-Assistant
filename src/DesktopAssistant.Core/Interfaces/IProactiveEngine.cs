using DesktopAssistant.Core.Models;

namespace DesktopAssistant.Core.Interfaces;

/// <summary>
/// Drives the proactive monitoring engine that observes system state
/// and emits suggestions without user input.
/// </summary>
public interface IProactiveEngine
{
    bool IsRunning { get; }
    event EventHandler<ProactiveSuggestion>? SuggestionGenerated;

    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync();
}
