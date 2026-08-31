using System.Windows;
using System.Windows.Threading;
using DesktopAssistant.Core.Configuration;
using DesktopAssistant.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.Avatar;

/// <summary>
/// Movement engine managing position, velocity, gravity, easing, and screen bounds.
/// Supports wandering and targeted movement, along with platforming physics.
/// </summary>
public sealed class AvatarMovementEngine
{
    private readonly DispatcherTimer _moveTimer;
    private readonly AvatarSettings _settings;
    private readonly ILogger<AvatarMovementEngine> _logger;
    private readonly IWindowTracker _windowTracker;
    private readonly Random _random = new();

    private double _x, _y;
    private double _velocityX, _velocityY;
    private double _targetX = double.NaN, _targetY = double.NaN;
    private double _minX, _minY, _maxX, _maxY;
    private bool _isWandering;
    private DateTime _nextWanderTime = DateTime.MinValue;
    private bool _facingRight = true;
    private bool _isGrounded = true;
    private List<WindowInfo> _cachedWindows = new();
    private int _windowUpdateTickCount = 0;
    private const int WindowUpdateIntervalTicks = 1; // Check every tick/frame again

    public event EventHandler<(double X, double Y)>? PositionChanged;
    public event EventHandler? ReachedTarget;
    public event EventHandler? ObstacleDetected;
    public bool FacingRight => _facingRight;
    public bool IsMoving => !double.IsNaN(_targetX) || Math.Abs(_velocityX) > 0.1 || Math.Abs(_velocityY) > 0.1;

    public AvatarMovementEngine(
        IOptions<AvatarSettings> settings, 
        ILogger<AvatarMovementEngine> logger,
        IWindowTracker windowTracker)
    {
        _settings = settings.Value;
        _logger = logger;
        _windowTracker = windowTracker;

        _moveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16) // ~60fps physics
        };
        _moveTimer.Tick += OnPhysicsTick;
        _moveTimer.Start();
    }

    public void SetPosition(double x, double y)
    {
        _x = x;
        _y = y;
    }

    public void SetBounds(double minX, double minY, double maxX, double maxY)
    {
        _minX = minX;
        _minY = minY;
        _maxX = maxX;
        _maxY = maxY;
    }

    public void MoveTo(double x, double y)
    {
        _targetX = Math.Clamp(x, _minX, _maxX);
        _targetY = Math.Clamp(y, _minY, _maxY);
    }

    public void StartWandering()
    {
        _isWandering = true;
        _nextWanderTime = DateTime.Now;
    }

    public void StopWandering()
    {
        _isWandering = false;
        _targetX = double.NaN;
        _targetY = double.NaN;
        _velocityX = 0;
        _velocityY = 0;
    }

    public void Jump()
    {
        if (_isGrounded)
        {
            _velocityY = -_settings.MovementSpeed * 2.5; // Jump strength
            _isGrounded = false;
        }
    }

    public void Stop()
    {
        _targetX = double.NaN;
        _targetY = double.NaN;
        _velocityX = 0;
        _velocityY = 0;
    }

    private double GetFloorY(double x, double defaultGround)
    {
        // Platformer logic disabled as per user request for free movement
        return defaultGround;
    }

    private void OnPhysicsTick(object? sender, EventArgs e)
    {
        bool moved = false;

        // Handle wandering
        if (_isWandering && DateTime.Now >= _nextWanderTime && double.IsNaN(_targetX))
        {
            PickWanderTarget();
        }

        // Move toward target
        if (!double.IsNaN(_targetX))
        {
            double dx = _targetX - _x;
            double dy = _targetY - _y;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            if (distance < 3.0)
            {
                // Arrived at target
                _x = _targetX;
                _y = _targetY;
                _targetX = double.NaN;
                _targetY = double.NaN;
                _velocityX = 0;
                _velocityY = 0;
                moved = true;
                ReachedTarget?.Invoke(this, EventArgs.Empty);

                if (_isWandering)
                {
                    var waitSeconds = _random.Next(
                        _settings.WanderIntervalMinSeconds,
                        _settings.WanderIntervalMaxSeconds + 1);
                    _nextWanderTime = DateTime.Now.AddSeconds(waitSeconds);
                }
            }
            else
            {
                // Eased movement
                double speed = _settings.MovementSpeed;
                double easeFactor = Math.Min(1.0, distance / 100.0) * 0.8 + 0.2;
                _velocityX = (dx / distance) * speed * easeFactor * 2.0;
                _velocityY = (dy / distance) * speed * easeFactor * 2.0;

                _facingRight = _velocityX > 0;
            }
        }

        // Apply velocity (horizontal)
        if (Math.Abs(_velocityX) > 0.01)
        {
            _x += _velocityX;
            // Apply friction
            _velocityX *= 0.85;

            moved = true;
        }

        // Apply velocity (vertical)
        if (Math.Abs(_velocityY) > 0.01)
        {
            _y += _velocityY;
            moved = true;
        }

        // Determine ground level dynamically
        double currentFloor = GetFloorY(_x, _maxY);

        // Clamp to screen bounds
        if (_x < _minX) { _x = _minX; _velocityX = Math.Abs(_velocityX) * 0.5; }
        if (_x > _maxX) { _x = _maxX; _velocityX = -Math.Abs(_velocityX) * 0.5; }
        if (_y < _minY) { _y = _minY; _velocityY = Math.Abs(_velocityY) * 0.5; }
        if (_y > _maxY) { _y = _maxY; _velocityY = -Math.Abs(_velocityY) * 0.5; }

        // Window Collisions (Walls) - Cache windows to avoid heavy system calls every frame
        _windowUpdateTickCount++;
        if (_windowUpdateTickCount >= WindowUpdateIntervalTicks || _cachedWindows.Count == 0)
        {
            _cachedWindows = _windowTracker.GetVisibleWindows();
            _windowUpdateTickCount = 0;
        }

        var windows = _cachedWindows;
        double charW = _settings.FrameWidth * _settings.Scale;
        double charH = _settings.FrameHeight * _settings.Scale;
        Rect charRect = new Rect(_x, _y, charW, charH);

        foreach (var win in windows)
        {
            double winArea = (double)win.Bounds.Width * win.Bounds.Height;
            double screenArea = (_maxX - _minX) * (_maxY - _minY);
            
            // Only collide if window < 50% of the screen area
            if (winArea > screenArea * 0.5) continue;
            if (win.Bounds.Width < 120 || win.Bounds.Height < 120) continue;

            Rect winRect = new Rect(win.Bounds.Left, win.Bounds.Top, win.Bounds.Width, win.Bounds.Height);

            if (charRect.IntersectsWith(winRect))
            {
                double distLeft = Math.Abs(_x + charW - winRect.Left);
                double distRight = Math.Abs(_x - winRect.Right);
                double distTop = Math.Abs(_y + charH - winRect.Top);
                double distBottom = Math.Abs(_y - winRect.Bottom);

                double min = Math.Min(Math.Min(distLeft, distRight), Math.Min(distTop, distBottom));

                // Natural restitution:
                const double restitution = 0.4;

                if (min == distLeft) { _x = winRect.Left - charW; _velocityX = -Math.Abs(_velocityX) * restitution; }
                else if (min == distRight) { _x = winRect.Right; _velocityX = Math.Abs(_velocityX) * restitution; }
                else if (min == distTop) { _y = winRect.Top - charH; _velocityY = -Math.Abs(_velocityY) * restitution; }
                else { _y = winRect.Bottom; _velocityY = Math.Abs(_velocityY) * restitution; }

                ObstacleDetected?.Invoke(this, EventArgs.Empty);
                _targetX = double.NaN;
                _targetY = double.NaN;
                
                // Short cooldown before next wander move
                if (_isWandering) _nextWanderTime = DateTime.Now.AddSeconds(0.4); 
                
                moved = true;
                break; 
            }
        }

        _isGrounded = _y >= _maxY - 10; 

        if (moved || (Math.Abs(_velocityX) < 0.1 && Math.Abs(_velocityY) < 0.1 && double.IsNaN(_targetX)))
        {
            PositionChanged?.Invoke(this, (_x, _y));
        }
    }

    private void PickWanderTarget()
    {
        double minDistance = 150;
        double targetX, targetY;
        int retries = 0;
        var windows = _cachedWindows;
        double charW = _settings.FrameWidth * _settings.Scale;
        double charH = _settings.FrameHeight * _settings.Scale;
        
        do {
            targetX = _minX + _random.NextDouble() * (_maxX - _minX);
            targetY = _minY + _random.NextDouble() * (_maxY - _minY);
            retries++;

            // Check if this target is inside any window
            bool insideWindow = false;
            Rect targetRect = new Rect(targetX, targetY, charW, charH);
            foreach (var win in windows)
            {
                Rect winRect = new Rect(win.Bounds.Left, win.Bounds.Top, win.Bounds.Width, win.Bounds.Height);
                if (targetRect.IntersectsWith(winRect))
                {
                    insideWindow = true;
                    break;
                }
            }

            if (!insideWindow && Math.Sqrt(Math.Pow(targetX - _x, 2) + Math.Pow(targetY - _y, 2)) >= minDistance)
            {
                break;
            }

        } while (retries < 20);
        
        MoveTo(targetX, targetY);
        
        if (_random.NextDouble() > 0.8)
        {
            Jump();
        }
    }
}
