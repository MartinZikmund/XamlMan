namespace XamlMan.Core;

/// <summary>Per-level tuning numbers. Speeds are fractions of <see cref="LevelTable.FullSpeedPixelsPerTick"/>.</summary>
internal sealed class LevelData
{
    public required int Level { get; init; }
    public required double PacManSpeed { get; init; }
    public required double PacManFrightSpeed { get; init; }
    public required double GhostSpeed { get; init; }
    public required double GhostFrightSpeed { get; init; }
    public required double GhostTunnelSpeed { get; init; }
    public required int FrightTicks { get; init; }
    public required int FlashCount { get; init; }
    public required int Elroy1Dots { get; init; }
    public required double Elroy1Speed { get; init; }
    public required int Elroy2Dots { get; init; }
    public required double Elroy2Speed { get; init; }
    public required FruitKind Fruit { get; init; }
    public required int FruitPoints { get; init; }

    /// <summary>Alternating scatter/chase durations in ticks, starting with scatter.</summary>
    public required IReadOnlyList<int> ModeDurations { get; init; }

    public required int StarvationTicks { get; init; }

    public int HouseDotLimit(GhostId ghost) => ghost switch
    {
        GhostId.Inky => Level == 1 ? 30 : 0,
        GhostId.Clyde => Level switch
        {
            1 => 60,
            2 => 50,
            _ => 0,
        },
        _ => 0,
    };
}

internal static class LevelTable
{
    public const double FullSpeedPixelsPerSecond = 75.75757625;
    public const double FullSpeedPixelsPerTick = FullSpeedPixelsPerSecond / TicksPerSecond;
    public const int Infinite = int.MaxValue;
    public const int TicksPerSecond = 60;

    private static readonly int[] s_level1Modes = [S(7), S(20), S(7), S(20), S(5), S(20), S(5), Infinite];
    private static readonly int[] s_level2To4Modes = [S(7), S(20), S(7), S(20), S(5), S(1033), 1, Infinite];
    private static readonly int[] s_level5PlusModes = [S(5), S(20), S(5), S(20), S(5), S(1037), 1, Infinite];

    // Fright seconds and flash counts for levels 1..18; later levels have none.
    private static readonly int[] s_frightSeconds = [6, 5, 4, 3, 2, 5, 2, 2, 1, 5, 2, 1, 1, 3, 1, 1, 0, 1];
    private static readonly int[] s_flashes = [5, 5, 5, 5, 5, 5, 5, 5, 3, 5, 5, 3, 3, 5, 3, 3, 0, 3];

    public static int SecondsToTicks(double seconds) => (int)Math.Round(seconds * TicksPerSecond);

    public static LevelData Get(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);

        (double pacMan, double pacManFright, double ghost, double ghostFright, double tunnel) = level switch
        {
            1 => (0.80, 0.90, 0.75, 0.50, 0.40),
            <= 4 => (0.90, 0.95, 0.85, 0.55, 0.45),
            <= 20 => (1.00, 1.00, 0.95, 0.60, 0.50),
            _ => (0.90, 0.90, 0.95, 0.60, 0.50),
        };

        (int elroy1Dots, double elroy1Speed, int elroy2Dots, double elroy2Speed) = level switch
        {
            1 => (20, 0.80, 10, 0.85),
            2 => (30, 0.90, 15, 0.95),
            <= 4 => (40, 0.90, 20, 0.95),
            5 => (40, 1.00, 20, 1.05),
            <= 8 => (50, 1.00, 25, 1.05),
            <= 11 => (60, 1.00, 30, 1.05),
            <= 14 => (80, 1.00, 40, 1.05),
            <= 18 => (100, 1.00, 50, 1.05),
            _ => (120, 1.00, 60, 1.05),
        };

        (FruitKind fruit, int fruitPoints) = level switch
        {
            1 => (FruitKind.Cherry, 100),
            2 => (FruitKind.Strawberry, 300),
            <= 4 => (FruitKind.Peach, 500),
            <= 6 => (FruitKind.Apple, 700),
            <= 8 => (FruitKind.Melon, 1000),
            <= 10 => (FruitKind.Galaxian, 2000),
            <= 12 => (FruitKind.Bell, 3000),
            _ => (FruitKind.Key, 5000),
        };

        bool hasFright = level <= s_frightSeconds.Length;

        return new LevelData
        {
            Level = level,
            PacManSpeed = pacMan,
            PacManFrightSpeed = pacManFright,
            GhostSpeed = ghost,
            GhostFrightSpeed = ghostFright,
            GhostTunnelSpeed = tunnel,
            FrightTicks = hasFright ? S(s_frightSeconds[level - 1]) : 0,
            FlashCount = hasFright ? s_flashes[level - 1] : 0,
            Elroy1Dots = elroy1Dots,
            Elroy1Speed = elroy1Speed,
            Elroy2Dots = elroy2Dots,
            Elroy2Speed = elroy2Speed,
            Fruit = fruit,
            FruitPoints = fruitPoints,
            ModeDurations = level switch
            {
                1 => s_level1Modes,
                <= 4 => s_level2To4Modes,
                _ => s_level5PlusModes,
            },
            StarvationTicks = level <= 4 ? S(4) : S(3),
        };
    }

    public static FruitKind FruitForLevel(int level) => Get(level).Fruit;

    private static int S(double seconds) => SecondsToTicks(seconds);
}
