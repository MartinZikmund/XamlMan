namespace XamlMan.Core.Tests;

public class PacManTests
{
    // Row 5 is an open corridor from column 1 to 26; (6, 5) is a four-way intersection.
    private const double Row5Y = 44;

    private readonly Maze _maze = new();

    [Test]
    public void Reset_StartsLeftMovingAtStartPosition()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(10, 10, Direction.Up, moving: false);

        pacMan.Reset();

        Assert.That((pacMan.X, pacMan.Y), Is.EqualTo((112.0, 188.0)));
        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Left));
        Assert.That(pacMan.IsMoving, Is.True);
        Assert.That(pacMan.IsVisible, Is.True);
        Assert.That(pacMan.DeathProgress, Is.EqualTo(0));
    }

    [Test]
    public void Reset_KeepsDesiredDirection()
    {
        PacMan pacMan = new();
        pacMan.DesiredDirection = Direction.Right;

        pacMan.Reset();

        Assert.That(pacMan.DesiredDirection, Is.EqualTo(Direction.Right));
    }

    [Test]
    public void MovesAlongCorridorAtGivenSpeed()
    {
        PacMan pacMan = new();
        pacMan.Reset();

        pacMan.Update(_maze, 1.25);

        Assert.That(pacMan.X, Is.EqualTo(110.75).Within(1e-9));
        Assert.That(pacMan.Y, Is.EqualTo(188.0));
        Assert.That(pacMan.DistanceTravelled, Is.EqualTo(1.25).Within(1e-9));
    }

    [Test]
    public void StopsAtTileCenterBeforeWall_AndKeepsFacing()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(3), Row5Y, Direction.Left, moving: true);

        for (int i = 0; i < 40; i++)
        {
            pacMan.Update(_maze, 1.1);
            Assert.That(pacMan.X, Is.GreaterThanOrEqualTo(Maze.TileCenter(1)));
        }

        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(1)));
        Assert.That(pacMan.IsMoving, Is.False);
        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Left));
    }

    [Test]
    public void LargeStep_IsSplitAtTileCenter()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(1) + 1, Row5Y, Direction.Left, moving: true);

        pacMan.Update(_maze, 5);

        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(1)));
        Assert.That(pacMan.IsMoving, Is.False);
    }

    [Test]
    public void LargeStep_TurnsExactlyAtCenterWhenOnlyThenPossible()
    {
        // Moving right from (5, 5) into (6, 5) with Down desired; (5, 6) is a wall so the turn waits for tile 6.
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(5), Row5Y, Direction.Right, moving: true);
        pacMan.DesiredDirection = Direction.Down;

        pacMan.Update(_maze, 11.5);

        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Down));
        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(6)).Within(1e-9));
        Assert.That(pacMan.Y, Is.EqualTo(Row5Y + 3.5).Within(1e-9));
    }

    [Test]
    public void PreTurn_CutsCornerTowardCenter()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(6) + 3, Row5Y, Direction.Left, moving: true);
        pacMan.DesiredDirection = Direction.Up;

        pacMan.Update(_maze, 1);
        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Up));
        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(6) + 2).Within(1e-9));
        Assert.That(pacMan.Y, Is.EqualTo(Row5Y - 1).Within(1e-9));

        pacMan.Update(_maze, 1);
        pacMan.Update(_maze, 1);
        pacMan.Update(_maze, 1);
        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(6)).Within(1e-9));
        Assert.That(pacMan.Y, Is.EqualTo(Row5Y - 4).Within(1e-9));
    }

    [Test]
    public void PostTurn_CutsCornerBackToCenter()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(6) - 2, Row5Y, Direction.Left, moving: true);
        pacMan.DesiredDirection = Direction.Down;

        pacMan.Update(_maze, 1);

        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Down));
        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(6) - 1).Within(1e-9));
        Assert.That(pacMan.Y, Is.EqualTo(Row5Y + 1).Within(1e-9));
    }

    [Test]
    public void TurnIntoWall_IsBufferedUntilPossible()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(8), Row5Y, Direction.Left, moving: true);
        pacMan.DesiredDirection = Direction.Up;

        pacMan.Update(_maze, 1);
        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Left));

        for (int i = 0; i < 20 && pacMan.Facing == Direction.Left; i++)
        {
            pacMan.Update(_maze, 1);
        }

        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Up));
        Assert.That(Maze.TileIndex(pacMan.X), Is.EqualTo(6));
    }

    [Test]
    public void Reversal_IsImmediate()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(10) + 3, Row5Y, Direction.Left, moving: true);
        pacMan.DesiredDirection = Direction.Right;

        pacMan.Update(_maze, 1);

        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Right));
        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(10) + 4).Within(1e-9));
    }

    [Test]
    public void StoppedPacMan_StartsMovingInWalkableDesiredDirection()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(1), Row5Y, Direction.Left, moving: false);

        pacMan.Update(_maze, 1);
        Assert.That(pacMan.IsMoving, Is.False);

        pacMan.DesiredDirection = Direction.Up;
        pacMan.Update(_maze, 1);

        Assert.That(pacMan.IsMoving, Is.True);
        Assert.That(pacMan.Facing, Is.EqualTo(Direction.Up));
        Assert.That(pacMan.Y, Is.EqualTo(Row5Y - 1).Within(1e-9));
    }

    [Test]
    public void StoppedPacMan_IgnoresDesiredDirectionIntoWall()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(1), Row5Y, Direction.Left, moving: false);
        pacMan.DesiredDirection = Direction.Left;

        pacMan.Update(_maze, 1);

        Assert.That(pacMan.IsMoving, Is.False);
        Assert.That(pacMan.X, Is.EqualTo(Maze.TileCenter(1)));
    }

    [Test]
    public void CannotEnterGhostHouseDoor()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(Maze.TileCenter(15), 92, Direction.Left, moving: true);
        pacMan.DesiredDirection = Direction.Down;

        for (int i = 0; i < 30; i++)
        {
            pacMan.Update(_maze, 1.3);
            Assert.That(pacMan.Y, Is.EqualTo(92.0));
        }
    }

    [Test]
    public void TunnelWrapsOnRow14()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(2, 116, Direction.Left, moving: true);

        bool wrapped = false;
        for (int i = 0; i < 20; i++)
        {
            pacMan.Update(_maze, 1.26);
            Assert.That(pacMan.X, Is.InRange(0.0, 223.9999));
            wrapped |= pacMan.X > 200;
        }

        Assert.That(wrapped, Is.True);
        Assert.That(pacMan.IsMoving, Is.True);
        Assert.That(pacMan.Y, Is.EqualTo(116.0));
    }

    [Test]
    public void TunnelWrapsRightToLeft()
    {
        PacMan pacMan = new();
        pacMan.PlaceAt(222, 116, Direction.Right, moving: true);

        for (int i = 0; i < 5; i++)
        {
            pacMan.Update(_maze, 1.26);
        }

        Assert.That(pacMan.X, Is.LessThan(10));
        Assert.That(pacMan.IsMoving, Is.True);
    }

    [Test]
    public void Pause_FreezesForGivenTicks()
    {
        PacMan pacMan = new();
        pacMan.Reset();
        pacMan.Pause(3);

        for (int i = 0; i < 3; i++)
        {
            pacMan.Update(_maze, 1);
            Assert.That(pacMan.X, Is.EqualTo(112.0));
        }

        pacMan.Update(_maze, 1);
        Assert.That(pacMan.X, Is.EqualTo(111.0).Within(1e-9));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void RandomSteering_NeverEntersWallsOrDoor_AndAlwaysPassesTileCenters(int seed)
    {
        GameRandom random = new(seed);
        PacMan pacMan = new();
        pacMan.Reset();
        Direction[] directions = [Direction.Up, Direction.Left, Direction.Down, Direction.Right];

        for (int tick = 0; tick < 20_000; tick++)
        {
            if (tick % 7 == 0)
            {
                pacMan.DesiredDirection = directions[random.Next(4)];
            }

            pacMan.Update(_maze, tick % 2 == 0 ? 1.262626 : 1.1363634);

            TileCoord tile = pacMan.Tile;
            Assert.That(_maze.IsWalkableForPacMan(tile.Column, tile.Row), Is.True, $"tick {tick}: ({pacMan.X}, {pacMan.Y})");
            Assert.That(pacMan.X, Is.InRange(0.0, 223.9999));
            Assert.That(pacMan.Y, Is.InRange(0.0, 247.9999));

            // Off-axis offset is bounded by the cornering window.
            double offAxis = pacMan.Facing.IsHorizontal()
                ? pacMan.Y - Maze.TileCenter(tile.Row)
                : pacMan.X - Maze.TileCenter(tile.Column);
            Assert.That(Math.Abs(offAxis), Is.LessThanOrEqualTo(4));
        }
    }
}
