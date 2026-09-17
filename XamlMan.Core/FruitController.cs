namespace XamlMan.Core;

internal sealed class FruitController
{
    public const double FruitX = 112;
    public const double FruitY = 140;
    private const int FirstFruitDots = 70;
    private const int SecondFruitDots = 170;
    private const int MinLifetimeTicks = 9 * LevelTable.TicksPerSecond;
    private const int MaxLifetimeTicks = 10 * LevelTable.TicksPerSecond;

    private readonly GameRandom _random;
    private int _remainingTicks;

    public FruitController(GameRandom random)
    {
        _random = random;
    }

    public Fruit? ActiveFruit { get; private set; }

    /// <summary>Seeded lifetime rolled for the current fruit.</summary>
    public int LifetimeTicks { get; private set; }

    public void OnDotsEaten(int dotsEaten, LevelData level)
    {
        if (dotsEaten is not (FirstFruitDots or SecondFruitDots))
        {
            return;
        }

        ActiveFruit = new Fruit(level.Fruit, FruitX, FruitY, level.FruitPoints);
        LifetimeTicks = MinLifetimeTicks + _random.Next(MaxLifetimeTicks - MinLifetimeTicks + 1);
        _remainingTicks = LifetimeTicks;
    }

    public void Tick()
    {
        if (ActiveFruit is null)
        {
            return;
        }

        _remainingTicks--;
        if (_remainingTicks <= 0)
        {
            ActiveFruit = null;
        }
    }

    /// <summary>Eats the active fruit when Pac-Man is on one of the two fruit tiles.</summary>
    public Fruit? TryEat(TileCoord pacManTile)
    {
        if (ActiveFruit is not { } fruit || pacManTile.Row != 17 || pacManTile.Column is not (13 or 14))
        {
            return null;
        }

        ActiveFruit = null;
        return fruit;
    }

    public void Clear() => ActiveFruit = null;
}
