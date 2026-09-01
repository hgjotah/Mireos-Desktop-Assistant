using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Interfaces;
using DesktopAssistant.Core.Models;
using DesktopAssistant.Proactive.Rules;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Proactive;

/// <summary>
/// Proactive monitoring engine that periodically evaluates rules against observed paths
/// and emits suggestions when conditions are met.
/// </summary>
public sealed class ProactiveEngine : IProactiveEngine
{
    private readonly IEnumerable<IProactiveRule> _rules;
    private readonly ISystemPathService _pathService;
    private readonly ProactiveSettings _settings;
    private readonly SuggestionMemory _memory;
    private readonly ILogger<ProactiveEngine> _logger;
    private CancellationTokenSource? _cts;
    private Task? _runningTask;

    public bool IsRunning => _runningTask is not null && !_runningTask.IsCompleted;
    public event EventHandler<ProactiveSuggestion>? SuggestionGenerated;

    public ProactiveEngine(
        IEnumerable<IProactiveRule> rules,
        ISystemPathService pathService,
        IOptions<ProactiveSettings> settings,
        ILogger<ProactiveEngine> logger)
    {
        _rules = rules;
        _pathService = pathService;
        _settings = settings.Value;
        _logger = logger;
        _memory = new SuggestionMemory(TimeSpan.FromMinutes(_settings.SuggestionCooldownMinutes));
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("Motor proactivo deshabilitado por configuración");
            return Task.CompletedTask;
        }

        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runningTask = RunLoopAsync(_cts.Token);
        _logger.LogInformation("Motor proactivo iniciado (intervalo: {Min} minutos)", _settings.CheckIntervalMinutes);
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        if (_cts is not null)
        {
            await _cts.CancelAsync();
            _cts.Dispose();
            _cts = null;
        }

        if (_runningTask is not null)
        {
            try { await _runningTask; } catch (OperationCanceledException) { }
            _runningTask = null;
        }

        _logger.LogInformation("Motor proactivo detenido");
    }

    private async Task RunLoopAsync(CancellationToken ct)
    {
        // Wait a bit before first check
        await Task.Delay(TimeSpan.FromMinutes(1), ct);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                EvaluateAll();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en ciclo proactivo");
            }

            await Task.Delay(TimeSpan.FromMinutes(_settings.CheckIntervalMinutes), ct);
        }
    }

    private void EvaluateAll()
    {
        var paths = _pathService.GetObservedPaths();
        _logger.LogDebug("Evaluando {Count} rutas con {Rules} reglas", paths.Count, _rules.Count());

        foreach (var path in paths)
        {
            foreach (var rule in _rules)
            {
                try
                {
                    if (!_memory.CanSuggest(rule.RuleId + ":" + path))
                        continue;

                    var suggestion = rule.Evaluate(path);
                    if (suggestion is not null)
                    {
                        _memory.RecordSuggestion(rule.RuleId + ":" + path);
                        _logger.LogInformation("Sugerencia proactiva generada: {Rule} en {Path}",
                            rule.RuleId, path);
                        SuggestionGenerated?.Invoke(this, suggestion);
                        return; // Only one suggestion per evaluation loop
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error evaluando regla {Rule} en {Path}", rule.RuleId, path);
                }
            }
        }
    }
}
