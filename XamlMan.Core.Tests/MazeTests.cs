namespace XamlMan.Core.Tests;

public class MazeTests
{
    [Test]
    public void ClassicLayout_Is28By31()
    {
        Assert.That(Maze.ClassicLayout, Has.Count.EqualTo(Maze.Rows));
        Assert.That(Maze.ClassicLayout, Has.All.Length.EqualTo(Maze.Columns));
        Assert.That(Maze.Columns, Is.EqualTo(28));
        Assert.That(Maze.Rows, Is.EqualTo(31));
        Assert.That(Maze.TileSize, Is.EqualTo(8));
    }

    [Test]
    public void ClassicLayout_Has240DotsAnd4Energizers()
    {
        Maze maze = new();
        int dots = 0;
        int energizers = 0;
        for (int row = 0; row < Maze.Rows; row++)
        {
            for (int column = 0; column < Maze.Columns; column++)
            {
                TileKind tile = maze.GetTile(column, row);
                if (tile == TileKind.Dot)
                {
                    dots++;
                }
                else if (tile == TileKind.Energizer)
                {
                    energizers++;
                }
            }
        }

        Assert.That(dots, Is.EqualTo(240));
        Assert.That(energizers, Is.EqualTo(4));
        Assert.That(maze.DotsRemaining, Is.EqualTo(244));
        Assert.That(maze.TotalDots, Is.EqualTo(244));
    }

    [TestCase(0, 0, TileKind.Wall)]
    [TestCase(1, 1, TileKind.Dot)]
    [TestCase(1, 3, TileKind.Energizer)]
    [TestCase(26, 3, TileKind.Energizer)]
    [TestCase(1, 23, TileKind.Energizer)]
    [TestCase(26, 23, TileKind.Energizer)]
    [TestCase(13, 12, TileKind.Door)]
    [TestCase(14, 12, TileKind.Door)]
    [TestCase(12, 12, TileKind.Wall)]
    [TestCase(13, 14, TileKind.Empty)]
    [TestCase(13, 23, TileKind.Empty)]
    [TestCase(14, 23, TileKind.Empty)]
    [TestCase(0, 14, TileKind.Empty)]
    [TestCase(27, 14, TileKind.Empty)]
    [TestCase(6, 14, TileKind.Dot)]
    [TestCase(21, 14, TileKind.Dot)]
    [TestCase(2, 11, TileKind.Empty)]
    [TestCase(13, 11, TileKind.Empty)]
    [TestCase(13, 10, TileKind.Wall)]
    public void GetTile_ReturnsLayoutTile(int column, int row, TileKind expected) =>
        Assert.That(new Maze().GetTile(column, row), Is.EqualTo(expected));

    [TestCase(-1, 5)]
    [TestCase(28, 5)]
    [TestCase(5, -1)]
    [TestCase(5, 31)]
    public void GetTile_OutsideMaze_IsWall(int column, int row) =>
        Assert.That(new Maze().GetTile(column, row), Is.EqualTo(TileKind.Wall));

    [Test]
    public void GetTile_OnTunnelRow_WrapsColumns()
    {
        Maze maze = new();
        Assert.That(maze.GetTile(-1, 14), Is.EqualTo(TileKind.Empty));
        Assert.That(maze.GetTile(28, 14), Is.EqualTo(TileKind.Empty));
        Assert.That(maze.GetTile(-22, 14), Is.EqualTo(TileKind.Dot));
    }

    [Test]
    public void Walkability_ExcludesWallsAndDoor()
    {
        Maze maze = new();
        Assert.That(maze.IsWalkableForPacMan(1, 1), Is.True);
        Assert.That(maze.IsWalkableForPacMan(0, 0), Is.False);
        Assert.That(maze.IsWalkableForPacMan(13, 12), Is.False);
        Assert.That(maze.IsWalkableForPacMan(-1, 14), Is.True);
        Assert.That(maze.IsWalkableForGhost(13, 12), Is.False);
        Assert.That(maze.IsWalkableForGhost(13, 12, canUseDoor: true), Is.True);
        Assert.That(maze.IsWalkableForGhost(12, 12, canUseDoor: true), Is.False);
        Assert.That(maze.IsWalkableForGhost(13, 11), Is.True);
    }

    [TestCase(0, 14, true)]
    [TestCase(5, 14, true)]
    [TestCase(6, 14, false)]
    [TestCase(21, 14, false)]
    [TestCase(22, 14, true)]
    [TestCase(27, 14, true)]
    [TestCase(-1, 14, true)]
    [TestCase(0, 13, false)]
    public void TunnelSlowTiles(int column, int row, bool expected) =>
        Assert.That(Maze.IsTunnelSlow(column, row), Is.EqualTo(expected));

    [TestCase(12, 11, true)]
    [TestCase(15, 11, true)]
    [TestCase(12, 23, true)]
    [TestCase(15, 23, true)]
    [TestCase(13, 11, false)]
    [TestCase(12, 22, false)]
    public void NoUpTurnTiles(int column, int row, bool expected) =>
        Assert.That(Maze.IsNoUpTurnTile(column, row), Is.EqualTo(expected));

    [Test]
    public void TryEat_ConsumesDotsAndEnergizers()
    {
        Maze maze = new();

        Assert.That(maze.TryEat(1, 1), Is.EqualTo(TileKind.Dot));
        Assert.That(maze.GetTile(1, 1), Is.EqualTo(TileKind.Empty));
        Assert.That(maze.DotsRemaining, Is.EqualTo(243));
        Assert.That(maze.DotsEaten, Is.EqualTo(1));

        Assert.That(maze.TryEat(1, 1), Is.EqualTo(TileKind.Empty));
        Assert.That(maze.DotsRemaining, Is.EqualTo(243));

        Assert.That(maze.TryEat(1, 3), Is.EqualTo(TileKind.Energizer));
        Assert.That(maze.DotsRemaining, Is.EqualTo(242));

        Assert.That(maze.TryEat(0, 0), Is.EqualTo(TileKind.Empty));
        Assert.That(maze.GetTile(0, 0), Is.EqualTo(TileKind.Wall));
    }

    [Test]
    public void RestoreDots_ResetsEatenTiles()
    {
        Maze maze = new();
        maze.TryEat(1, 1);
        maze.TryEat(1, 3);

        maze.RestoreDots();

        Assert.That(maze.GetTile(1, 1), Is.EqualTo(TileKind.Dot));
        Assert.That(maze.GetTile(1, 3), Is.EqualTo(TileKind.Energizer));
        Assert.That(maze.DotsRemaining, Is.EqualTo(244));
    }

    [Test]
    public void ClearDotsExcept_LeavesRequestedCount()
    {
        Maze maze = new();
        maze.ClearDotsExcept(5);
        Assert.That(maze.DotsRemaining, Is.EqualTo(5));
    }

    [TestCase(-1, 27)]
    [TestCase(0, 0)]
    [TestCase(27, 27)]
    [TestCase(28, 0)]
    public void WrapColumn_WrapsIntoMaze(int column, int expected) =>
        Assert.That(Maze.WrapColumn(column), Is.EqualTo(expected));

    [TestCase(0.0, 0)]
    [TestCase(7.99, 0)]
    [TestCase(8.0, 1)]
    [TestCase(-0.5, -1)]
    [TestCase(223.9, 27)]
    public void TileIndex_FloorsCoordinate(double coordinate, int expected) =>
        Assert.That(Maze.TileIndex(coordinate), Is.EqualTo(expected));

    [Test]
    public void TileCenter_IsMiddleOfTile() => Assert.That(Maze.TileCenter(13), Is.EqualTo(108.0));

    [Test]
    public void OuterAreasBesideHouse_AreNotReachable()
    {
        Maze maze = new();
        Assert.That(ReachableFrom(maze, 13, 23), Has.No.Member((2, 11)));
        Assert.That(ReachableFrom(maze, 13, 23), Has.Member((0, 14)));
        Assert.That(ReachableFrom(maze, 13, 23), Has.No.Member((13, 14)));
    }

    private static HashSet<(int Column, int Row)> ReachableFrom(Maze maze, int column, int row)
    {
        HashSet<(int, int)> visited = new() { (column, row) };
        Queue<(int Column, int Row)> queue = new();
        queue.Enqueue((column, row));
        while (queue.Count > 0)
        {
            var (c, r) = queue.Dequeue();
            foreach (Direction direction in new[] { Direction.Up, Direction.Left, Direction.Down, Direction.Right })
            {
                int nc = Maze.WrapColumn(c + direction.DeltaX());
                int nr = r + direction.DeltaY();
                if (maze.IsWalkableForPacMan(nc, nr) && visited.Add((nc, nr)))
                {
                    queue.Enqueue((nc, nr));
                }
            }
        }

        return visited;
    }
}
