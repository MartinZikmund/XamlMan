namespace XamlMan.Core.Tests;

public class FrightControllerTests
{
    [Test]
    public void Level1_LastsSixSeconds()
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(1));

        Assert.That(fright.IsActive, Is.True);
        for (int i = 0; i < 359; i++)
        {
            Assert.That(fright.Tick(), Is.False);
            Assert.That(fright.IsActive, Is.True);
        }

        Assert.That(fright.Tick(), Is.True);
        Assert.That(fright.IsActive, Is.False);
        Assert.That(fright.Tick(), Is.False);
    }

    [Test]
    public void Level1_FlashingStartsWhenRemainingIsTwoSeconds()
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(1));

        Advance(fright, 239);
        Assert.That(fright.RemainingTicks, Is.EqualTo(121));
        Assert.That(fright.IsFlashing, Is.False);

        Advance(fright, 1);
        Assert.That(fright.RemainingTicks, Is.EqualTo(120));
        Assert.That(fright.IsFlashing, Is.True);
        Assert.That(fright.IsFlashWhite, Is.True);

        Advance(fright, 11);
        Assert.That(fright.IsFlashWhite, Is.True);
        Advance(fright, 1);
        Assert.That(fright.IsFlashWhite, Is.False);
        Advance(fright, 12);
        Assert.That(fright.IsFlashWhite, Is.True);
    }

    [TestCase(9, 60, 72)]
    [TestCase(12, 60, 72)]
    [TestCase(2, 300, 120)]
    public void FlashWindow_IsFlashesTimesPointFourSeconds(int level, int frightTicks, int flashTicks)
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(level));

        Assert.That(fright.RemainingTicks, Is.EqualTo(frightTicks));
        Assert.That(fright.IsFlashing, Is.EqualTo(frightTicks <= flashTicks));
    }

    [TestCase(17)]
    [TestCase(19)]
    [TestCase(21)]
    public void ZeroFrightTime_DoesNotActivate(int level)
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(level));
        Assert.That(fright.IsActive, Is.False);
    }

    [Test]
    public void GhostPoints_DoubleAndResetPerEnergizer()
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(1));

        Assert.That(fright.NextGhostPoints(), Is.EqualTo(200));
        Assert.That(fright.NextGhostPoints(), Is.EqualTo(400));
        Assert.That(fright.NextGhostPoints(), Is.EqualTo(800));
        Assert.That(fright.NextGhostPoints(), Is.EqualTo(1600));

        fright.Start(LevelTable.Get(1));
        Assert.That(fright.NextGhostPoints(), Is.EqualTo(200));
    }

    [Test]
    public void Restart_RefreshesDuration()
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(1));
        Advance(fright, 300);

        fright.Start(LevelTable.Get(1));

        Assert.That(fright.RemainingTicks, Is.EqualTo(360));
        Assert.That(fright.IsFlashing, Is.False);
    }

    [Test]
    public void Stop_Deactivates()
    {
        FrightController fright = new();
        fright.Start(LevelTable.Get(1));
        fright.Stop();
        Assert.That(fright.IsActive, Is.False);
        Assert.That(fright.IsFlashing, Is.False);
    }

    private static void Advance(FrightController fright, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            fright.Tick();
        }
    }
}
