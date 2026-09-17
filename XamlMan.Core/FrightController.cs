namespace XamlMan.Core;

internal sealed class FrightController
{
    private const int TicksPerFlash = 24;
    private const int TicksPerFlashHalf = TicksPerFlash / 2;

    private int _flashCount;
    private int _ghostsEaten;

    public int RemainingTicks { get; private set; }

    public bool IsActive => RemainingTicks > 0;

    public bool IsFlashing => IsActive && RemainingTicks <= _flashCount * TicksPerFlash;

    /// <summary>During flashing: white for the first half of each 0.4 s flash, blue for the second.</summary>
    public bool IsFlashWhite => IsFlashing && ((_flashCount * TicksPerFlash) - RemainingTicks) % TicksPerFlash < TicksPerFlashHalf;

    public void Start(LevelData level)
    {
        RemainingTicks = level.FrightTicks;
        _flashCount = level.FlashCount;
        _ghostsEaten = 0;
    }

    public void Stop() => RemainingTicks = 0;

    /// <summary>Returns true on the tick the fright period ends.</summary>
    public bool Tick()
    {
        if (!IsActive)
        {
            return false;
        }

        RemainingTicks--;
        return RemainingTicks == 0;
    }

    public int NextGhostPoints()
    {
        int points = 200 << Math.Min(_ghostsEaten, 3);
        _ghostsEaten++;
        return points;
    }
}
