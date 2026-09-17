namespace XamlMan.Core.Tests;

public class GhostTests
{
    private const double Row5Y = 44;
    private readonly Maze _maze = new();
    private readonly GameRandom _random = new(7);

    [TestCase(GhostId.Blinky, 112, 92, GhostState.Active, Direction.Left)]
    [TestCase(GhostId.Pinky, 112, 116, GhostState.InHouse, Direction.Down)]
    [TestCase(GhostId.Inky, 96, 116, GhostState.InHouse, Direction.Up)]
    [TestCase(GhostId.Clyde, 128, 116, GhostState.InHouse, Direction.Up)]
    public void Reset_PlacesGhostAtStart(GhostId id, double x, double y, GhostState state, Direction facing)
    {
        Ghost ghost = new(id);
        ghost.BecomeEyes();

        ghost.Reset();

        Assert.That(ghost.Id, Is.EqualTo(id));
        Assert.That((ghost.X, ghost.Y), Is.EqualTo((x, y)));
        Assert.That(ghost.State, Is.EqualTo(state));
        Assert.That(ghost.Facing, Is.EqualTo(facing));
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Normal));
        Assert.That(ghost.IsVisible, Is.True);
    }

    [Test]
    public void InHouse_BobsWithinFourPixels()
    {
        Ghost ghost = new(GhostId.Inky);
        double minY = double.MaxValue;
        double maxY = double.MinValue;

        for (int i = 0; i < 500; i++)
        {
            ghost.Update(_maze, 0.47, default, restrictUpTurns: true, _random);
            minY = Math.Min(minY, ghost.Y);
            maxY = Math.Max(maxY, ghost.Y);
            Assert.That(ghost.X, Is.EqualTo(96.0));
        }

        Assert.That(minY, Is.EqualTo(112.0).Within(1e-9));
        Assert.That(maxY, Is.EqualTo(120.0).Within(1e-9));
    }

    [TestCase(GhostId.Inky, Direction.Right)]
    [TestCase(GhostId.Clyde, Direction.Left)]
    [TestCase(GhostId.Pinky, Direction.Up)]
    public void Leaving_MovesToCenterColumnThenUpToExit(GhostId id, Direction firstFacing)
    {
        Ghost ghost = new(id);
        double startY = ghost.Y;
        ghost.StartLeaving();
        Assert.That(ghost.State, Is.EqualTo(GhostState.Leaving));

        ghost.Update(_maze, 0.5, default, restrictUpTurns: true, _random);
        Assert.That(ghost.Facing, Is.EqualTo(firstFacing));

        int ticks = 0;
        while (ghost.State == GhostState.Leaving && ticks++ < 1000)
        {
            if (ghost.X != 112)
            {
                Assert.That(ghost.Y, Is.EqualTo(startY));
            }

            ghost.Update(_maze, 0.5, default, restrictUpTurns: true, _random);
        }

        Assert.That(ghost.State, Is.EqualTo(GhostState.Active));
        Assert.That((ghost.X, ghost.Y), Is.EqualTo((112.0, 92.0)));
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Left));
    }

    [Test]
    public void StartLeaving_IgnoredWhenNotInHouse()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.StartLeaving();
        Assert.That(ghost.State, Is.EqualTo(GhostState.Active));
    }

    [Test]
    public void Active_TurnsTowardTargetAtTileCenter()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(5), Row5Y, Direction.Right);

        for (int i = 0; i < 10; i++)
        {
            ghost.Update(_maze, 1, new TileCoord(6, 20), restrictUpTurns: true, _random);
        }

        Assert.That(ghost.Facing, Is.EqualTo(Direction.Down));
        Assert.That(ghost.X, Is.EqualTo(Maze.TileCenter(6)));
        Assert.That(ghost.Y, Is.EqualTo(Row5Y + 2).Within(1e-9));
    }

    [Test]
    public void Active_LargeStepIsSplitAtTileCenter()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(5), Row5Y, Direction.Right);

        ghost.Update(_maze, 11, new TileCoord(6, 20), restrictUpTurns: true, _random);

        Assert.That(ghost.X, Is.EqualTo(Maze.TileCenter(6)));
        Assert.That(ghost.Y, Is.EqualTo(Row5Y + 3).Within(1e-9));
    }

    [TestCase(true, Direction.Left)]
    [TestCase(false, Direction.Up)]
    public void NoUpTurnTile_BlocksUpOnlyWhenRestricted(bool restricted, Direction expected)
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(13), 92, Direction.Left);

        for (int i = 0; i < 9; i++)
        {
            ghost.Update(_maze, 1, new TileCoord(12, -20), restricted, _random);
        }

        Assert.That(ghost.Facing, Is.EqualTo(expected));
    }

    [Test]
    public void Reverse_MidTile_FlipsDirection()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(6) - 2, Row5Y, Direction.Right);

        Assert.That(ghost.Reverse(), Is.True);
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Left));

        ghost.Update(_maze, 1, new TileCoord(0, 0), restrictUpTurns: true, _random);
        Assert.That(ghost.X, Is.EqualTo(Maze.TileCenter(6) - 3).Within(1e-9));
    }

    [Test]
    public void Reverse_AtCenterAfterDecision_HeadsBackWhereItCameFrom()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(5), Row5Y, Direction.Right);
        ghost.Update(_maze, 8, new TileCoord(6, 20), restrictUpTurns: true, _random);
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Down));

        ghost.Reverse();

        Assert.That(ghost.Facing, Is.EqualTo(Direction.Left));
        ghost.Update(_maze, 1, new TileCoord(6, 20), restrictUpTurns: true, _random);
        Assert.That((ghost.X, ghost.Y), Is.EqualTo((Maze.TileCenter(6) - 1, Row5Y)));
    }

    [Test]
    public void DoubleReverse_AtCenter_RestoresChosenDirection()
    {
        // (1, 1) corner: arriving from the right the only way on is Down; Left is a wall.
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(2), Maze.TileCenter(1), Direction.Left);
        ghost.Update(_maze, 8, new TileCoord(0, 0), restrictUpTurns: true, _random);
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Down));

        ghost.Reverse();
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Right));

        ghost.Reverse();
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Down));
    }

    [TestCase(GhostState.InHouse)]
    [TestCase(GhostState.Leaving)]
    [TestCase(GhostState.Eyes)]
    public void Reverse_IgnoredUnlessActive(GhostState state)
    {
        Ghost ghost = new(GhostId.Inky);
        if (state == GhostState.Leaving)
        {
            ghost.StartLeaving();
        }
        else if (state == GhostState.Eyes)
        {
            ghost.PlaceActive(Maze.TileCenter(6) - 2, Row5Y, Direction.Right);
            ghost.BecomeEyes();
        }

        Direction facing = ghost.Facing;

        Assert.That(ghost.Reverse(), Is.False);
        Assert.That(ghost.Facing, Is.EqualTo(facing));
    }

    [Test]
    public void CanCollideWithPacMan_OnlyOutsideTheHouseAndNotAsEyes()
    {
        Ghost ghost = new(GhostId.Pinky);
        Assert.That(ghost.CanCollideWithPacMan, Is.False);

        ghost.StartLeaving();
        while (ghost.Y >= 96)
        {
            Assert.That(ghost.CanCollideWithPacMan, Is.False);
            ghost.Update(_maze, 0.47, default, restrictUpTurns: true, _random);
        }

        Assert.That(ghost.State, Is.EqualTo(GhostState.Leaving));
        Assert.That(ghost.CanCollideWithPacMan, Is.True);

        ghost.PlaceActive(Maze.TileCenter(6), Row5Y, Direction.Right);
        Assert.That(ghost.CanCollideWithPacMan, Is.True);

        ghost.BecomeEyes();
        Assert.That(ghost.CanCollideWithPacMan, Is.False);
    }

    [Test]
    public void BecomeEyes_WhileLeavingAboveTheDoor_GoesStraightBackIntoTheHouse()
    {
        Ghost ghost = new(GhostId.Pinky);
        ghost.StartLeaving();
        while (ghost.Y >= 96)
        {
            ghost.Update(_maze, 0.47, default, restrictUpTurns: true, _random);
        }

        ghost.Frighten();
        ghost.BecomeEyes();

        Assert.That(ghost.State, Is.EqualTo(GhostState.Entering));
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Eyes));

        int ticks = 0;
        while (ghost.State == GhostState.Entering && ticks++ < 100)
        {
            ghost.Update(_maze, 1.8939, GhostTargeting.HouseExitTile, restrictUpTurns: false, _random);
            Assert.That(ghost.X, Is.EqualTo(Ghost.HouseExitX));
        }

        Assert.That(ghost.State, Is.EqualTo(GhostState.Leaving));
        Assert.That(ghost.Y, Is.EqualTo(Ghost.HouseCenterY));
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Normal));
    }

    [Test]
    public void Look_ReflectsFrightAndEyes()
    {
        Ghost ghost = new(GhostId.Pinky);
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Normal));

        ghost.Frighten();
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Frightened));

        ghost.SetFlash(true);
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.FrightenedFlash));

        ghost.SetFlash(false);
        ghost.BecomeEyes();
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Eyes));
        Assert.That(ghost.IsFrightened, Is.False);

        ghost.Frighten();
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Eyes));
    }

    [Test]
    public void EndFright_RestoresNormalLook()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.Frighten();
        ghost.EndFright();
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Normal));
    }

    [Test]
    public void Eyes_ReturnHome_EnterHouse_ReviveAndLeave()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(1), Maze.TileCenter(29), Direction.Right);
        ghost.Frighten();
        ghost.BecomeEyes();

        List<GhostState> states = new() { ghost.State };
        int ticks = 0;
        while (ghost.State != GhostState.Active && ticks++ < 5000)
        {
            TileCoord target = GhostTargeting.HouseExitTile;
            ghost.Update(_maze, 1.8939, target, restrictUpTurns: false, _random);
            if (states[^1] != ghost.State)
            {
                states.Add(ghost.State);
            }

            if (ghost.State == GhostState.Entering)
            {
                Assert.That(ghost.X, Is.EqualTo(112.0));
                Assert.That(ghost.Look, Is.EqualTo(GhostLook.Eyes));
            }

            if (ghost.State is GhostState.Eyes)
            {
                TileCoord tile = ghost.Tile;
                Assert.That(_maze.IsWalkableForGhost(tile.Column, tile.Row), Is.True);
            }
        }

        Assert.That(states, Is.EqualTo(new[] { GhostState.Eyes, GhostState.Entering, GhostState.Leaving, GhostState.Active }));
        Assert.That((ghost.X, ghost.Y), Is.EqualTo((112.0, 92.0)));
        Assert.That(ghost.Look, Is.EqualTo(GhostLook.Normal));
        Assert.That(ghost.Facing, Is.EqualTo(Direction.Left));
    }

    [Test]
    public void Tunnel_WrapsGhost()
    {
        Ghost ghost = new(GhostId.Blinky);
        ghost.PlaceActive(Maze.TileCenter(1), 116, Direction.Left);

        bool wrapped = false;
        for (int i = 0; i < 20; i++)
        {
            ghost.Update(_maze, 1, new TileCoord(20, 14), restrictUpTurns: true, _random);
            Assert.That(ghost.X, Is.InRange(0.0, 223.9999));
            wrapped |= ghost.X > 200;
        }

        Assert.That(wrapped, Is.True);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void Fuzz_ActiveGhostsNeverEnterWallsOrDoor(int seed)
    {
        GameRandom random = new(seed);
        Ghost ghost = new(GhostId.Blinky);
        TileCoord target = new(0, 0);

        for (int tick = 0; tick < 30_000; tick++)
        {
            if (tick % 500 == 0)
            {
                target = new TileCoord(random.Next(40) - 6, random.Next(44) - 6);
            }

            if (random.Next(300) == 0)
            {
                ghost.Reverse();
            }

            if (tick % 2000 == 0)
            {
                ghost.Frighten();
            }
            else if (tick % 2000 == 1000)
            {
                ghost.EndFright();
            }

            ghost.Update(_maze, tick % 3 == 0 ? 0.5 : 1.3, target, restrictUpTurns: true, random);

            TileCoord tile = ghost.Tile;
            Assert.That(_maze.IsWalkableForGhost(tile.Column, tile.Row), Is.True, $"tick {tick}: ({ghost.X}, {ghost.Y})");
            Assert.That(ghost.X, Is.InRange(0.0, 223.9999));
            Assert.That(ghost.Y, Is.InRange(0.0, 247.9999));
        }
    }
}
