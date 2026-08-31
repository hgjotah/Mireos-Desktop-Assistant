using System.Windows;
using System.Windows.Threading;
using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Enums;
using DesktopAssistant.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Avatar;

/// <summary>
/// Main avatar controller implementing IAvatarController.
/// Coordinates the window, state machine, animation, and movement engines.
/// </summary>
public sealed class AvatarController : IAvatarController
{
    private readonly AvatarStateMachine _stateMachine;
    private readonly AvatarMovementEngine _movementEngine;
    private readonly AvatarAnimationEngine _animationEngine;
    private readonly AvatarBehaviorEngine _behaviorEngine;
    private readonly AvatarSettings _settings;
    private readonly ILogger<AvatarController> _logger;
    private AvatarWindow? _window;
    private DispatcherTimer? _reactionTimer;
    private bool _isLocked;

    public AvatarState CurrentState => _stateMachine.CurrentState;
    public bool IsVisible => _window?.IsVisible ?? false;

    public AvatarController(
        AvatarStateMachine stateMachine,
        AvatarMovementEngine movementEngine,
        AvatarAnimationEngine animationEngine,
        AvatarBehaviorEngine behaviorEngine,
        IOptions<AvatarSettings> settings,
        ILogger<AvatarController> logger)
    {
        _stateMachine = stateMachine;
        _movementEngine = movementEngine;
        _animationEngine = animationEngine;
        _behaviorEngine = behaviorEngine;
        _settings = settings.Value;
        _logger = logger;

        _movementEngine.ObstacleDetected += (_, _) =>
        {
            if (_stateMachine.CurrentState != AvatarState.Alert)
            {
                PlayReaction(AvatarState.Alert, 800); // Short alert when hitting a window
            }
        };

        _movementEngine.PositionChanged += (_, coords) =>
        {
             var state = _stateMachine.CurrentState;
             
             // Only auto-transition if we are in movement-related states
             if (state != AvatarState.Walking && state != AvatarState.Idle) 
                 return;

             if (state == AvatarState.Walking && !_movementEngine.IsMoving)
             {
                 _stateMachine.TransitionTo(AvatarState.Idle);
             }
             else if (state == AvatarState.Idle && _movementEngine.IsMoving)
             {
                 _stateMachine.TransitionTo(AvatarState.Walking);
             }
        };
    }

    public void Show()
    {
        if (_window is null)
        {
            _window = new AvatarWindow(_animationEngine, _movementEngine, _stateMachine, _behaviorEngine);
            // Smaller sprites means smaller window
            _window.Width = _settings.FrameWidth * _settings.Scale;
            // Add a bit for labels if any, but since it's 32x32 let's be tight
            _window.Height = (_settings.FrameHeight * _settings.Scale) + 30; 
            _window.Topmost = _settings.Topmost;
        }

        _window.Show();

        if (_settings.EnableWandering)
        {
            _movementEngine.StartWandering();
        }

        _logger.LogInformation("Avatar mostrado");
    }

    public void Hide()
    {
        _window?.Hide();
        _movementEngine.StopWandering();
        _logger.LogInformation("Avatar oculto");
    }

    public void SetState(AvatarState state)
    {
        _stateMachine.TransitionTo(state);
    }

    public void MoveTo(double x, double y)
    {
        if (_isLocked) return;
        _stateMachine.TransitionTo(AvatarState.Walking);
        _movementEngine.MoveTo(x, y);
        _movementEngine.ReachedTarget += OnReachedTarget;
    }

    public void MoveToScreenPosition(double normalizedX, double normalizedY)
    {
        var screen = SystemParameters.WorkArea;
        var x = screen.Left + normalizedX * (screen.Width - (_settings.FrameWidth * _settings.Scale));
        var y = screen.Top + normalizedY * (screen.Height - (_settings.FrameHeight * _settings.Scale));
        MoveTo(x, y);
    }

    public void StartWandering()
    {
        if (_isLocked) return;
        _movementEngine.StartWandering();
        _logger.LogDebug("Wandering activado");
    }

    public void StopWandering()
    {
        _movementEngine.StopWandering();
        _logger.LogDebug("Wandering desactivado");
    }

    public void PlayReaction(AvatarState reaction, int durationMs = 2000)
    {
        if (_isLocked) return;
        _stateMachine.ForceState(reaction);
        _movementEngine.StopWandering();

        _reactionTimer?.Stop();
        _reactionTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(durationMs)
        };
        _reactionTimer.Tick += (_, _) =>
        {
            _reactionTimer.Stop();
            _stateMachine.TransitionTo(AvatarState.Idle);
            if (_settings.EnableWandering)
            {
                _movementEngine.StartWandering();
            }
        };
        _reactionTimer.Start();

        _logger.LogDebug("Reacción del avatar: {Reaction} durante {Duration}ms", reaction, durationMs);
    }

    public void SetTopmost(bool topmost)
    {
        if (_window is not null)
        {
            _window.Topmost = topmost;
        }
    }

    public void ShowThought(string text)
    {
        _window?.ShowThought(text);
    }

    private void OnReachedTarget(object? sender, EventArgs e)
    {
        _movementEngine.ReachedTarget -= OnReachedTarget;
        // Don't transition to Idle here, let the physics signal it
        _logger.LogDebug("Target reached");
    }

    public void LockState(AvatarState state)
    {
        _isLocked = true;
        _logger.LogDebug("Avatar bloqueado en estado: {State}", state);
        _stateMachine.ForceState(state);
        _movementEngine.StopWandering();
        _movementEngine.Stop();
        _reactionTimer?.Stop();
    }

    public void UnlockState()
    {
        _isLocked = false;
        _logger.LogDebug("Avatar desbloqueado");
        _stateMachine.TransitionTo(AvatarState.Idle);
        if (_settings.EnableWandering)
        {
            _movementEngine.StartWandering();
        }
    }

    public void Shutdown()
    {
        _animationEngine.Stop();
        _movementEngine.Stop();
        _window?.Close();
        _window = null;
    }
}
