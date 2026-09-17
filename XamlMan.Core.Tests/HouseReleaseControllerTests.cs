namespace XamlMan.Core.Tests;

public class HouseReleaseControllerTests
{
    private readonly bool[] _inHouse = new bool[4];
    private HouseReleaseController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _inHouse[(int)GhostId.Blinky] = false;
        _inHouse[(int)GhostId.Pinky] = true;
        _inHouse[(int)GhostId.Inky] = true;
        _inHouse[(int)GhostId.Clyde] = true;
        _controller = new(id => _inHouse[(int)id]);
    }

    [Test]
    public void Level1_PinkyLeavesImmediately_InkyAfter30_ClydeAfter60()
    {
        _controller.StartLevel(LevelTable.Get(1));

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Pinky));
        Assert.That(Tick(), Is.Null);

        EatDots(29);
        Assert.That(Tick(), Is.Null);
        EatDots(1);
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));

        EatDots(59);
        Assert.That(Tick(), Is.Null);
        EatDots(1);
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Clyde));
    }

    [Test]
    public void DotsOnlyCountForPreferredGhost()
    {
        _controller.StartLevel(LevelTable.Get(1));
        _inHouse[(int)GhostId.Pinky] = false;

        EatDots(30);

        Assert.That(_controller.PersonalCounter(GhostId.Inky), Is.EqualTo(30));
        Assert.That(_controller.PersonalCounter(GhostId.Clyde), Is.EqualTo(0));
    }

    [Test]
    public void Level2_InkyImmediate_ClydeAfter50()
    {
        _controller.StartLevel(LevelTable.Get(2));

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Pinky));
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));
        Assert.That(Tick(), Is.Null);
        EatDots(49);
        Assert.That(Tick(), Is.Null);
        EatDots(1);
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Clyde));
    }

    [Test]
    public void Level3_AllLeaveOnConsecutiveTicks()
    {
        _controller.StartLevel(LevelTable.Get(3));

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Pinky));
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Clyde));
        Assert.That(Tick(), Is.Null);
    }

    [Test]
    public void AfterDeath_GlobalCounterReleasesAt7And17_AndDisablesAt32()
    {
        _controller.StartLevel(LevelTable.Get(3));
        _controller.OnLifeLost();

        Assert.That(_controller.IsGlobalCounterActive, Is.True);
        Assert.That(Tick(), Is.Null);

        EatDots(6);
        Assert.That(Tick(), Is.Null);
        EatDots(1);
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Pinky));

        EatDots(9);
        Assert.That(Tick(), Is.Null);
        EatDots(1);
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));

        EatDots(14);
        Assert.That(Tick(), Is.Null);
        EatDots(1);
        Assert.That(Tick(), Is.Null);
        Assert.That(_controller.IsGlobalCounterActive, Is.False);

        // Personal counters resume; Clyde's level 3 limit is 0.
        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Clyde));
    }

    [Test]
    public void GlobalCounter_StaysActiveIfClydeIsOutAt32()
    {
        _controller.StartLevel(LevelTable.Get(3));
        _controller.OnLifeLost();
        _inHouse[(int)GhostId.Clyde] = false;

        EatDots(32);
        Tick();

        Assert.That(_controller.IsGlobalCounterActive, Is.True);
    }

    [Test]
    public void GlobalCounter_DisablesPersonalCounting()
    {
        _controller.StartLevel(LevelTable.Get(1));
        _controller.OnLifeLost();

        EatDots(5);

        Assert.That(_controller.GlobalCounter, Is.EqualTo(5));
        Assert.That(_controller.PersonalCounter(GhostId.Pinky), Is.EqualTo(0));
    }

    [Test]
    public void StarvationTimer_ReleasesPreferredGhostAfterFourSeconds()
    {
        _controller.StartLevel(LevelTable.Get(1));
        _inHouse[(int)GhostId.Pinky] = false;

        for (int i = 0; i < 239; i++)
        {
            Assert.That(Tick(), Is.Null);
        }

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));

        for (int i = 0; i < 239; i++)
        {
            Assert.That(Tick(), Is.Null);
        }

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Clyde));
    }

    [Test]
    public void StarvationTimer_IsThreeSecondsFromLevel5()
    {
        _controller.StartLevel(LevelTable.Get(5));
        _controller.OnLifeLost();

        for (int i = 0; i < 179; i++)
        {
            Assert.That(Tick(), Is.Null);
        }

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Pinky));
    }

    [Test]
    public void StarvationTimer_ResetsWhenDotEaten()
    {
        _controller.StartLevel(LevelTable.Get(1));
        _inHouse[(int)GhostId.Pinky] = false;

        for (int i = 0; i < 200; i++)
        {
            Tick();
        }

        EatDots(1);

        for (int i = 0; i < 239; i++)
        {
            Assert.That(Tick(), Is.Null);
        }

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));
    }

    [Test]
    public void StarvationTimer_DotEatenDuringTick_RestartsFullTimer()
    {
        _controller.StartLevel(LevelTable.Get(1));
        _inHouse[(int)GhostId.Pinky] = false;
        Tick();

        _controller.TickStarvationTimer();
        _controller.OnDotEaten();
        Assert.That(_controller.TryRelease(), Is.Null);
        Assert.That(_controller.StarvationTicks, Is.EqualTo(0));

        for (int i = 0; i < 239; i++)
        {
            Assert.That(Tick(), Is.Null);
        }

        Assert.That(TickAndRelease(), Is.EqualTo(GhostId.Inky));
    }

    [Test]
    public void StartLevel_ResetsCounters()
    {
        _controller.StartLevel(LevelTable.Get(1));
        _controller.OnLifeLost();
        EatDots(3);

        _controller.StartLevel(LevelTable.Get(1));

        Assert.That(_controller.IsGlobalCounterActive, Is.False);
        Assert.That(_controller.GlobalCounter, Is.EqualTo(0));
        Assert.That(_controller.PersonalCounter(GhostId.Pinky), Is.EqualTo(0));
    }

    /// <summary>One game tick in which nothing is eaten.</summary>
    private GhostId? Tick()
    {
        _controller.TickStarvationTimer();
        return _controller.TryRelease();
    }

    private GhostId? TickAndRelease()
    {
        GhostId? released = Tick();
        if (released is { } id)
        {
            _inHouse[(int)id] = false;
        }

        return released;
    }

    private void EatDots(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _controller.OnDotEaten();
        }
    }
}
