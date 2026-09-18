using System.Diagnostics;
using XamlMan.Core;

namespace XamlMan.Gameplay;

/// <summary>
/// Drives the engine at a fixed 60 Hz from <see cref="CompositionTarget.Rendering"/> and renders once per frame.
/// </summary>
public sealed class GameLoop
{
    private const int MaxTicksPerFrame = 5;

    private readonly Action _tick;
    private readonly Action _render;
    private readonly FixedStepClock _clock = new(1.0 / Game.TicksPerSecond, MaxTicksPerFrame);
    private long _lastTimestamp;
    private bool _isRunning;
    private bool _isPaused;

    public GameLoop(Action tick, Action render)
    {
        _tick = tick;
        _render = render;
    }

    /// <summary>While paused no ticks run (and no time accumulates), but frames are still rendered.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            _isPaused = value;
            _clock.Reset();
        }
    }

    public void Start()
    {
        if (_isRunning)
        {
            return;
        }

        _isRunning = true;
        _clock.Reset();
        _lastTimestamp = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += OnRendering;
    }

    public void Stop()
    {
        if (!_isRunning)
        {
            return;
        }

        _isRunning = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        long now = Stopwatch.GetTimestamp();
        long elapsed = now - _lastTimestamp;
        _lastTimestamp = now;

        if (!_isPaused)
        {
            int ticks = _clock.Advance(elapsed / (double)Stopwatch.Frequency);
            for (int i = 0; i < ticks; i++)
            {
                _tick();
            }
        }

        _render();
    }
}
