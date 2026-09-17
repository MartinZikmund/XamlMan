namespace XamlMan.Core.Tests;

public class LevelTableTests
{
    [Test]
    public void FullSpeed_MatchesSpec() =>
        Assert.That(LevelTable.FullSpeedPixelsPerTick, Is.EqualTo(1.262626).Within(1e-6));

    [TestCase(1, 0.80, 0.90, 0.75, 0.50, 0.40)]
    [TestCase(2, 0.90, 0.95, 0.85, 0.55, 0.45)]
    [TestCase(4, 0.90, 0.95, 0.85, 0.55, 0.45)]
    [TestCase(5, 1.00, 1.00, 0.95, 0.60, 0.50)]
    [TestCase(20, 1.00, 1.00, 0.95, 0.60, 0.50)]
    [TestCase(21, 0.90, 0.90, 0.95, 0.60, 0.50)]
    [TestCase(255, 0.90, 0.90, 0.95, 0.60, 0.50)]
    public void Speeds(int level, double pacMan, double pacManFright, double ghost, double ghostFright, double tunnel)
    {
        LevelData data = LevelTable.Get(level);
        Assert.That(data.PacManSpeed, Is.EqualTo(pacMan).Within(1e-9));
        Assert.That(data.PacManFrightSpeed, Is.EqualTo(pacManFright).Within(1e-9));
        Assert.That(data.GhostSpeed, Is.EqualTo(ghost).Within(1e-9));
        Assert.That(data.GhostFrightSpeed, Is.EqualTo(ghostFright).Within(1e-9));
        Assert.That(data.GhostTunnelSpeed, Is.EqualTo(tunnel).Within(1e-9));
    }

    [TestCase(1, 6, 5)]
    [TestCase(2, 5, 5)]
    [TestCase(3, 4, 5)]
    [TestCase(4, 3, 5)]
    [TestCase(5, 2, 5)]
    [TestCase(6, 5, 5)]
    [TestCase(7, 2, 5)]
    [TestCase(8, 2, 5)]
    [TestCase(9, 1, 3)]
    [TestCase(10, 5, 5)]
    [TestCase(11, 2, 5)]
    [TestCase(12, 1, 3)]
    [TestCase(13, 1, 3)]
    [TestCase(14, 3, 5)]
    [TestCase(15, 1, 3)]
    [TestCase(16, 1, 3)]
    [TestCase(17, 0, 0)]
    [TestCase(18, 1, 3)]
    [TestCase(19, 0, 0)]
    [TestCase(20, 0, 0)]
    [TestCase(21, 0, 0)]
    [TestCase(99, 0, 0)]
    public void FrightTimeAndFlashes(int level, int seconds, int flashes)
    {
        LevelData data = LevelTable.Get(level);
        Assert.That(data.FrightTicks, Is.EqualTo(seconds * 60));
        Assert.That(data.FlashCount, Is.EqualTo(flashes));
    }

    [TestCase(1, 20, 0.80, 10, 0.85)]
    [TestCase(2, 30, 0.90, 15, 0.95)]
    [TestCase(3, 40, 0.90, 20, 0.95)]
    [TestCase(4, 40, 0.90, 20, 0.95)]
    [TestCase(5, 40, 1.00, 20, 1.05)]
    [TestCase(6, 50, 1.00, 25, 1.05)]
    [TestCase(8, 50, 1.00, 25, 1.05)]
    [TestCase(9, 60, 1.00, 30, 1.05)]
    [TestCase(11, 60, 1.00, 30, 1.05)]
    [TestCase(12, 80, 1.00, 40, 1.05)]
    [TestCase(14, 80, 1.00, 40, 1.05)]
    [TestCase(15, 100, 1.00, 50, 1.05)]
    [TestCase(18, 100, 1.00, 50, 1.05)]
    [TestCase(19, 120, 1.00, 60, 1.05)]
    [TestCase(40, 120, 1.00, 60, 1.05)]
    public void CruiseElroy(int level, int elroy1Dots, double elroy1Speed, int elroy2Dots, double elroy2Speed)
    {
        LevelData data = LevelTable.Get(level);
        Assert.That(data.Elroy1Dots, Is.EqualTo(elroy1Dots));
        Assert.That(data.Elroy1Speed, Is.EqualTo(elroy1Speed).Within(1e-9));
        Assert.That(data.Elroy2Dots, Is.EqualTo(elroy2Dots));
        Assert.That(data.Elroy2Speed, Is.EqualTo(elroy2Speed).Within(1e-9));
    }

    [TestCase(1, FruitKind.Cherry, 100)]
    [TestCase(2, FruitKind.Strawberry, 300)]
    [TestCase(3, FruitKind.Peach, 500)]
    [TestCase(4, FruitKind.Peach, 500)]
    [TestCase(5, FruitKind.Apple, 700)]
    [TestCase(6, FruitKind.Apple, 700)]
    [TestCase(7, FruitKind.Melon, 1000)]
    [TestCase(8, FruitKind.Melon, 1000)]
    [TestCase(9, FruitKind.Galaxian, 2000)]
    [TestCase(10, FruitKind.Galaxian, 2000)]
    [TestCase(11, FruitKind.Bell, 3000)]
    [TestCase(12, FruitKind.Bell, 3000)]
    [TestCase(13, FruitKind.Key, 5000)]
    [TestCase(100, FruitKind.Key, 5000)]
    public void Fruit(int level, FruitKind kind, int points)
    {
        LevelData data = LevelTable.Get(level);
        Assert.That(data.Fruit, Is.EqualTo(kind));
        Assert.That(data.FruitPoints, Is.EqualTo(points));
    }

    [Test]
    public void ScatterChaseSchedule_Level1() =>
        Assert.That(LevelTable.Get(1).ModeDurations, Is.EqualTo(new[] { 420, 1200, 420, 1200, 300, 1200, 300, LevelTable.Infinite }));

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void ScatterChaseSchedule_Levels2To4(int level) =>
        Assert.That(LevelTable.Get(level).ModeDurations, Is.EqualTo(new[] { 420, 1200, 420, 1200, 300, 61980, 1, LevelTable.Infinite }));

    [TestCase(5)]
    [TestCase(21)]
    public void ScatterChaseSchedule_Level5AndUp(int level) =>
        Assert.That(LevelTable.Get(level).ModeDurations, Is.EqualTo(new[] { 300, 1200, 300, 1200, 300, 62220, 1, LevelTable.Infinite }));

    [TestCase(1, 0, 30, 60)]
    [TestCase(2, 0, 0, 50)]
    [TestCase(3, 0, 0, 0)]
    public void HouseDotLimits(int level, int pinky, int inky, int clyde)
    {
        LevelData data = LevelTable.Get(level);
        Assert.That(data.HouseDotLimit(GhostId.Pinky), Is.EqualTo(pinky));
        Assert.That(data.HouseDotLimit(GhostId.Inky), Is.EqualTo(inky));
        Assert.That(data.HouseDotLimit(GhostId.Clyde), Is.EqualTo(clyde));
    }

    [TestCase(1, 240)]
    [TestCase(4, 240)]
    [TestCase(5, 180)]
    [TestCase(30, 180)]
    public void StarvationTimer(int level, int ticks) =>
        Assert.That(LevelTable.Get(level).StarvationTicks, Is.EqualTo(ticks));

    [Test]
    public void SecondsToTicks_Rounds()
    {
        Assert.That(LevelTable.SecondsToTicks(1.0 / 60), Is.EqualTo(1));
        Assert.That(LevelTable.SecondsToTicks(0.2), Is.EqualTo(12));
        Assert.That(LevelTable.SecondsToTicks(1033), Is.EqualTo(61980));
    }

    [TestCase(0)]
    [TestCase(-3)]
    public void InvalidLevel_Throws(int level) =>
        Assert.That(() => LevelTable.Get(level), Throws.TypeOf<ArgumentOutOfRangeException>());
}
