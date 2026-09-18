namespace XamlMan.Core;

/// <summary>
/// Turns the irregular intervals between frames into a whole number of fixed engine steps.
/// </summary>
/// <remarks>
/// A plain accumulator judders on a display whose refresh rate matches the step: its leftover time settles on a
/// step boundary and the jitter in when the frame callback runs then flips frames between 0 and 2 steps. Frame
/// times within <see cref="SnapToleranceFraction"/> of a whole number of steps are therefore snapped to it, which
/// keeps the cadence at exactly one step per frame. Snapping is only allowed while the simulated time stays within
/// <see cref="MaxDriftSteps"/> of real time, so the game cannot run fast or slow on a display that is merely close
/// to 60 Hz.
/// </remarks>
public sealed class FixedStepClock
{
    /// <summary>How far a frame time may be from a whole number of steps and still be snapped to it.</summary>
    private const double SnapToleranceFraction = 0.3;

    /// <summary>How far the simulated time may run ahead of or behind real time before it is pulled back.</summary>
    private const double MaxDriftSteps = 2;

    /// <summary>How much of a step the leftover time may be nudged by in one frame while correcting the drift.</summary>
    private const double MaxCorrectionFraction = 0.02;

    private readonly double _step;
    private readonly int _maxStepsPerFrame;
    private double _accumulator;
    private double _drift;
    private bool _isFirstFrame;

    public FixedStepClock(double stepSeconds, int maxStepsPerFrame)
    {
        if (stepSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stepSeconds));
        }

        if (maxStepsPerFrame < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxStepsPerFrame));
        }

        _step = stepSeconds;
        _maxStepsPerFrame = maxStepsPerFrame;
        Reset();
    }

    /// <summary>Starts over: the leftover time is centered in a step and the drift is forgiven.</summary>
    public void Reset()
    {
        _accumulator = _step / 2;
        _drift = 0;
        _isFirstFrame = true;
    }

    /// <summary>Returns how many steps to run for a frame that took <paramref name="elapsedSeconds"/>.</summary>
    public int Advance(double elapsedSeconds)
    {
        if (_isFirstFrame)
        {
            // The time since Start() is a partial frame; using it would offset the cadence for no gain.
            _isFirstFrame = false;
            return 0;
        }

        if (elapsedSeconds > 0)
        {
            _accumulator += Snap(elapsedSeconds);
        }

        int steps = 0;
        while (_accumulator >= _step && steps < _maxStepsPerFrame)
        {
            _accumulator -= _step;
            steps++;
        }

        _drift += (steps * _step) - Math.Max(0, elapsedSeconds);

        if (_accumulator >= _step)
        {
            // Too far behind to catch up: drop the backlog instead of spiralling, and forgive the lost time.
            _accumulator = _step / 2;
            _drift = 0;
            return steps;
        }

        if (Math.Abs(_drift) > _step * MaxDriftSteps)
        {
            // Nudge the leftover time so the next skipped or doubled step arrives soon and settles the drift.
            double correction = Math.Clamp(_drift, -_step * MaxCorrectionFraction, _step * MaxCorrectionFraction);
            _accumulator = Math.Clamp(_accumulator - correction, 0, _step);
        }

        return steps;
    }

    private double Snap(double elapsedSeconds)
    {
        int steps = (int)Math.Round(elapsedSeconds / _step);
        if (steps < 1 || steps > _maxStepsPerFrame)
        {
            return elapsedSeconds;
        }

        double snapped = steps * _step;
        if (Math.Abs(snapped - elapsedSeconds) > _step * SnapToleranceFraction
            || Math.Abs(_drift + snapped - elapsedSeconds) > _step * MaxDriftSteps)
        {
            return elapsedSeconds;
        }

        return snapped;
    }
}
