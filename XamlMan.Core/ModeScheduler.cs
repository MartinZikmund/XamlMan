namespace XamlMan.Core;

internal enum GhostMode
{
    Scatter,
    Chase,
}

/// <summary>Drives the scatter/chase schedule for a level. The timer is paused while ghosts are frightened.</summary>
internal sealed class ModeScheduler
{
    private IReadOnlyList<int> _durations = LevelTable.Get(1).ModeDurations;
    private int _elapsed;

    public int PhaseIndex { get; private set; }

    public GhostMode Mode => PhaseIndex % 2 == 0 ? GhostMode.Scatter : GhostMode.Chase;

    public void Reset(LevelData level)
    {
        _durations = level.ModeDurations;
        PhaseIndex = 0;
        _elapsed = 0;
    }

    /// <summary>Advances the timer by one tick. Returns true when the mode switched.</summary>
    public bool Tick(bool frightened)
    {
        if (frightened || PhaseIndex >= _durations.Count - 1)
        {
            return false;
        }

        _elapsed++;
        if (_elapsed < _durations[PhaseIndex])
        {
            return false;
        }

        PhaseIndex++;
        _elapsed = 0;
        return true;
    }
}
