namespace XamlMan.Core;

/// <summary>Decides when Pinky, Inky and Clyde leave the ghost house (spec 7.4).</summary>
internal sealed class HouseReleaseController
{
    private const int PinkyGlobalLimit = 7;
    private const int InkyGlobalLimit = 17;
    private const int ClydeGlobalLimit = 32;

    private readonly Func<GhostId, bool> _isInHouse;
    private readonly int[] _personalCounters = new int[4];
    private LevelData _level = LevelTable.Get(1);

    public HouseReleaseController(Func<GhostId, bool> isInHouse)
    {
        _isInHouse = isInHouse;
    }

    public bool IsGlobalCounterActive { get; private set; }

    public int GlobalCounter { get; private set; }

    public int StarvationTicks { get; private set; }

    public int PersonalCounter(GhostId ghost) => _personalCounters[(int)ghost];

    public void StartLevel(LevelData level)
    {
        _level = level;
        Array.Clear(_personalCounters);
        IsGlobalCounterActive = false;
        GlobalCounter = 0;
        StarvationTicks = 0;
    }

    public void OnLifeLost()
    {
        IsGlobalCounterActive = true;
        GlobalCounter = 0;
        StarvationTicks = 0;
    }

    public void OnDotEaten()
    {
        StarvationTicks = 0;
        if (IsGlobalCounterActive)
        {
            GlobalCounter++;
        }
        else if (PreferredGhost() is { } preferred)
        {
            _personalCounters[(int)preferred]++;
        }
    }

    /// <summary>Called at the start of a tick, before anything is eaten, so a dot eaten this tick restarts a full timer.</summary>
    public void TickStarvationTimer() => StarvationTicks++;

    /// <summary>Returns the ghost to release this tick, if any.</summary>
    public GhostId? TryRelease()
    {
        GhostId? preferred = PreferredGhost();
        if (preferred is null)
        {
            return null;
        }

        if (IsGlobalCounterActive)
        {
            if (GlobalCounter == PinkyGlobalLimit && _isInHouse(GhostId.Pinky))
            {
                return GhostId.Pinky;
            }

            if (GlobalCounter == InkyGlobalLimit && _isInHouse(GhostId.Inky))
            {
                return GhostId.Inky;
            }

            if (GlobalCounter == ClydeGlobalLimit && _isInHouse(GhostId.Clyde))
            {
                IsGlobalCounterActive = false;
            }
        }
        else if (_personalCounters[(int)preferred.Value] >= _level.HouseDotLimit(preferred.Value))
        {
            return preferred;
        }

        if (StarvationTicks >= _level.StarvationTicks)
        {
            StarvationTicks = 0;
            return preferred;
        }

        return null;
    }

    private GhostId? PreferredGhost()
    {
        if (_isInHouse(GhostId.Pinky))
        {
            return GhostId.Pinky;
        }

        if (_isInHouse(GhostId.Inky))
        {
            return GhostId.Inky;
        }

        return _isInHouse(GhostId.Clyde) ? GhostId.Clyde : null;
    }
}
