using System.Windows.Threading;
using DesktopAssistant.Core.Enums;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.Avatar;

/// <summary>
/// Reverted behavior engine: Focus on wandering and idling.
/// Triggers specific animations via external events (Chat, Path blocked, etc.)
/// </summary>
public sealed class AvatarBehaviorEngine
{
    private readonly AvatarMovementEngine _movement;
    private readonly AvatarStateMachine _stateMachine;
    private readonly ILogger<AvatarBehaviorEngine> _logger;
    private readonly DispatcherTimer _moodTimer;
    private readonly Random _random = new();

    private BehaviorState _currentBehavior = BehaviorState.Wandering;

    private enum BehaviorState
    {
        Wandering,
        Idling
    }

    public AvatarBehaviorEngine(
        AvatarMovementEngine movement,
        AvatarStateMachine stateMachine,
        ILogger<AvatarBehaviorEngine> logger)
    {
        _movement = movement;
        _stateMachine = stateMachine;
        _logger = logger;

        _moodTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(4)
        };
        _moodTimer.Tick += OnMoodTick;
    }

    public void Start()
    {
        _moodTimer.Start();
        SetBehavior(BehaviorState.Wandering);
    }

    public void Stop()
    {
        _moodTimer.Stop();
        _movement.StopWandering();
    }

    private void SetBehavior(BehaviorState newState)
    {
        _currentBehavior = newState;
        
        switch (_currentBehavior)
        {
            case BehaviorState.Wandering:
                _movement.StartWandering();
                break;
            case BehaviorState.Idling:
                _movement.StopWandering();
                _stateMachine.TransitionTo(AvatarState.Idle);
                // Random jump (a bit more often now per user request)
                if (_random.NextDouble() > 0.5) _movement.Jump();
                break;
        }
    }

    private void OnMoodTick(object? sender, EventArgs e)
    {
        if (_random.NextDouble() < 0.5)
        {
            var next = _currentBehavior == BehaviorState.Wandering ? BehaviorState.Idling : BehaviorState.Wandering;
            SetBehavior(next);
        }
    }
}
