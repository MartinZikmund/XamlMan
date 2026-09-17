namespace XamlMan.Core.Tests;

public class FruitControllerTests
{
    [TestCase(69, false)]
    [TestCase(70, true)]
    [TestCase(71, false)]
    [TestCase(169, false)]
    [TestCase(170, true)]
    [TestCase(244, false)]
    public void SpawnsAt70And170Dots(int dotsEaten, bool spawns)
    {
        FruitController controller = new(new GameRandom(1));
        controller.OnDotsEaten(dotsEaten, LevelTable.Get(1));
        Assert.That(controller.ActiveFruit is not null, Is.EqualTo(spawns));
    }

    [TestCase(1, FruitKind.Cherry, 100)]
    [TestCase(2, FruitKind.Strawberry, 300)]
    [TestCase(4, FruitKind.Peach, 500)]
    [TestCase(6, FruitKind.Apple, 700)]
    [TestCase(8, FruitKind.Melon, 1000)]
    [TestCase(10, FruitKind.Galaxian, 2000)]
    [TestCase(12, FruitKind.Bell, 3000)]
    [TestCase(13, FruitKind.Key, 5000)]
    public void FruitKindAndPointsFollowLevel(int level, FruitKind kind, int points)
    {
        FruitController controller = new(new GameRandom(1));
        controller.OnDotsEaten(70, LevelTable.Get(level));
        Assert.That(controller.ActiveFruit, Is.EqualTo(new Fruit(kind, 112, 140, points)));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    [TestCase(7)]
    [TestCase(8)]
    public void DisappearsAfterNineToTenSeconds(int seed)
    {
        FruitController controller = new(new GameRandom(seed));
        controller.OnDotsEaten(70, LevelTable.Get(1));

        int ticks = 0;
        while (controller.ActiveFruit is not null)
        {
            controller.Tick();
            ticks++;
        }

        Assert.That(ticks, Is.InRange(540, 600));
    }

    [TestCase(13, 17, true)]
    [TestCase(14, 17, true)]
    [TestCase(12, 17, false)]
    [TestCase(13, 16, false)]
    public void EatenOnFruitTiles(int column, int row, bool eaten)
    {
        FruitController controller = new(new GameRandom(1));
        controller.OnDotsEaten(70, LevelTable.Get(1));

        Fruit? result = controller.TryEat(new TileCoord(column, row));

        Assert.That(result is not null, Is.EqualTo(eaten));
        Assert.That(controller.ActiveFruit is null, Is.EqualTo(eaten));
    }

    [Test]
    public void NothingToEat_WithoutFruit() =>
        Assert.That(new FruitController(new GameRandom(1)).TryEat(new TileCoord(13, 17)), Is.Null);

    [Test]
    public void Clear_RemovesFruit()
    {
        FruitController controller = new(new GameRandom(1));
        controller.OnDotsEaten(70, LevelTable.Get(1));
        controller.Clear();
        Assert.That(controller.ActiveFruit, Is.Null);
    }
}
