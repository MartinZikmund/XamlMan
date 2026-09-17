namespace XamlMan.Core.Tests;

public class ModeSchedulerTests
{
    [Test]
    public void StartsInScatter()
    {
        ModeScheduler scheduler = new();
        scheduler.Reset(LevelTable.Get(1));
        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Scatter));
    }

    [Test]
    public void Level1_SwitchTimes() =>
        Assert.That(SwitchTicks(1, 200_000), Is.EqualTo(new long[] { 420, 1620, 2040, 3240, 3540, 4740, 5040 }));

    [TestCase(2)]
    [TestCase(4)]
    public void Level2To4_SwitchTimes(int level) =>
        Assert.That(SwitchTicks(level, 200_000), Is.EqualTo(new long[] { 420, 1620, 2040, 3240, 3540, 65520, 65521 }));

    [TestCase(5)]
    [TestCase(30)]
    public void Level5Plus_SwitchTimes(int level) =>
        Assert.That(SwitchTicks(level, 200_000), Is.EqualTo(new long[] { 300, 1500, 1800, 3000, 3300, 65520, 65521 }));

    [Test]
    public void ModesAlternate_EndingInChase()
    {
        ModeScheduler scheduler = new();
        scheduler.Reset(LevelTable.Get(1));

        for (int i = 0; i < 419; i++)
        {
            Assert.That(scheduler.Tick(frightened: false), Is.False);
        }

        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Scatter));
        Assert.That(scheduler.Tick(frightened: false), Is.True);
        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Chase));

        for (int i = 0; i < 1200; i++)
        {
            scheduler.Tick(frightened: false);
        }

        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Scatter));

        for (int i = 0; i < 100_000; i++)
        {
            scheduler.Tick(frightened: false);
        }

        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Chase));
    }

    [Test]
    public void TimerPausesWhileFrightened()
    {
        ModeScheduler scheduler = new();
        scheduler.Reset(LevelTable.Get(1));

        for (int i = 0; i < 400; i++)
        {
            scheduler.Tick(frightened: false);
        }

        for (int i = 0; i < 1000; i++)
        {
            Assert.That(scheduler.Tick(frightened: true), Is.False);
        }

        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Scatter));

        for (int i = 0; i < 19; i++)
        {
            scheduler.Tick(frightened: false);
        }

        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Scatter));
        Assert.That(scheduler.Tick(frightened: false), Is.True);
        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Chase));
    }

    [Test]
    public void Reset_RestartsSchedule()
    {
        ModeScheduler scheduler = new();
        scheduler.Reset(LevelTable.Get(1));
        for (int i = 0; i < 500; i++)
        {
            scheduler.Tick(frightened: false);
        }

        scheduler.Reset(LevelTable.Get(1));

        Assert.That(scheduler.Mode, Is.EqualTo(GhostMode.Scatter));
        Assert.That(SwitchTicks(scheduler, 1000), Is.EqualTo(new long[] { 420 }));
    }

    private static long[] SwitchTicks(int level, int ticks)
    {
        ModeScheduler scheduler = new();
        scheduler.Reset(LevelTable.Get(level));
        return SwitchTicks(scheduler, ticks);
    }

    private static long[] SwitchTicks(ModeScheduler scheduler, int ticks)
    {
        List<long> switches = new();
        for (long tick = 1; tick <= ticks; tick++)
        {
            if (scheduler.Tick(frightened: false))
            {
                switches.Add(tick);
            }
        }

        return switches.ToArray();
    }
}
