using XamlMan.Core;

namespace XamlMan.Input;

/// <summary>
/// Recognizes swipes while the pointer is still dragging, and taps (press and release without a swipe).
/// A drag reports one direction until it moves at least the threshold in a different direction.
/// Only one pointer is tracked at a time, so a second finger resting on the screen cannot steal the gesture.
/// </summary>
internal sealed class SwipeGestureTracker
{
    public const double DefaultThreshold = 20;

    private readonly double _threshold;
    private uint _pointerId;
    private bool _isTracking;
    private bool _hasSwiped;
    private double _anchorX;
    private double _anchorY;
    private Direction _direction;

    public SwipeGestureTracker(double threshold = DefaultThreshold)
    {
        _threshold = threshold;
    }

    public bool IsTracking => _isTracking;

    /// <summary>Starts tracking a pointer; returns false when another pointer is already being tracked.</summary>
    public bool Begin(uint pointerId, double x, double y)
    {
        if (_isTracking && pointerId != _pointerId)
        {
            return false;
        }

        _pointerId = pointerId;
        _isTracking = true;
        _hasSwiped = false;
        _anchorX = x;
        _anchorY = y;
        _direction = Direction.None;
        return true;
    }

    /// <summary>Returns a newly recognized direction, or <see cref="Direction.None"/>.</summary>
    public Direction Move(uint pointerId, double x, double y)
    {
        if (!_isTracking || pointerId != _pointerId)
        {
            return Direction.None;
        }

        double dx = x - _anchorX;
        double dy = y - _anchorY;
        double absX = Math.Abs(dx);
        double absY = Math.Abs(dy);
        if (Math.Max(absX, absY) < _threshold)
        {
            return Direction.None;
        }

        Direction direction = absX >= absY
            ? (dx < 0 ? Direction.Left : Direction.Right)
            : (dy < 0 ? Direction.Up : Direction.Down);

        // Re-anchor so a turn later in the same drag is measured from here.
        _anchorX = x;
        _anchorY = y;
        _hasSwiped = true;
        if (direction == _direction)
        {
            return Direction.None;
        }

        _direction = direction;
        return direction;
    }

    /// <summary>Ends the gesture; returns true when it was a tap.</summary>
    public bool End(uint pointerId)
    {
        if (!_isTracking || pointerId != _pointerId)
        {
            return false;
        }

        _isTracking = false;
        return !_hasSwiped;
    }

    /// <summary>Drops the gesture, but only if <paramref name="pointerId"/> is the one being tracked.</summary>
    public void Cancel(uint pointerId)
    {
        if (_isTracking && pointerId == _pointerId)
        {
            _isTracking = false;
        }
    }
}
