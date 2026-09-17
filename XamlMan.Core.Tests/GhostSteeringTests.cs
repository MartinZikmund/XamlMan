namespace XamlMan.Core.Tests;

public class GhostSteeringTests
{
    private readonly Maze _maze = new();

    // Tile (6, 5) is a four-way intersection.
    [Test]
    public void PicksNeighborClosestToTarget() =>
        Assert.That(Choose(new(6, 5), Direction.Right, target: new(6, 20)), Is.EqualTo(Direction.Down));

    [Test]
    public void NeverPicksReverse() =>
        Assert.That(Choose(new(6, 5), Direction.Right, target: new(0, 5)), Is.Not.EqualTo(Direction.Left));

    [Test]
    public void TieBreak_UpBeatsRight() =>
        Assert.That(Choose(new(6, 5), Direction.Right, target: new(7, 4)), Is.EqualTo(Direction.Up));

    [Test]
    public void TieBreak_LeftBeatsDown() =>
        Assert.That(Choose(new(6, 5), Direction.Left, target: new(5, 6)), Is.EqualTo(Direction.Left));

    [Test]
    public void TieBreak_DownBeatsRight() =>
        Assert.That(Choose(new(6, 5), Direction.Down, target: new(7, 6)), Is.EqualTo(Direction.Down));

    [Test]
    public void TieBreak_UpBeatsLeftDownRight_WhenAllEqual() =>
        Assert.That(Choose(new(6, 5), Direction.Right, target: new(6, 5)), Is.EqualTo(Direction.Up));

    [Test]
    public void ExcludesWalls() =>
        // (1, 1) corner: only Right and Down are open.
        Assert.That(Choose(new(1, 1), Direction.Up, target: new(-10, -10)), Is.EqualTo(Direction.Right));

    [Test]
    public void ExcludesDoor() =>
        // (13, 11) sits above the door; heading right, the door below is not a candidate.
        Assert.That(Choose(new(13, 11), Direction.Right, target: new(13, 14)), Is.EqualTo(Direction.Right));

    [TestCase(12, 11, Direction.Left)]
    [TestCase(15, 11, Direction.Right)]
    [TestCase(12, 23, Direction.Left)]
    [TestCase(15, 23, Direction.Right)]
    public void NoUpTurnTiles_BlockUpInScatterAndChase(int column, int row, Direction heading)
    {
        TileCoord tile = new(column, row);
        TileCoord above = new(column, -20);

        Assert.That(GhostSteering.ChooseDirection(_maze, tile, heading, above, restrictUpTurns: true), Is.Not.EqualTo(Direction.Up));
        Assert.That(GhostSteering.ChooseDirection(_maze, tile, heading, above, restrictUpTurns: false), Is.EqualTo(Direction.Up));
    }

    [Test]
    public void TunnelNeighborsWrap() =>
        Assert.That(Choose(new(0, 14), Direction.Left, target: new(0, 14)), Is.EqualTo(Direction.Left));

    [Test]
    public void NoCandidates_FallsBackToReverse() =>
        Assert.That(Choose(new(0, 0), Direction.Left, target: new(5, 5)), Is.EqualTo(Direction.Right));

    // At (6, 5) heading Right: Left is the reverse, so a Left roll moves on to Down.
    [TestCase(0, Direction.Up)]
    [TestCase(1, Direction.Down)]
    [TestCase(2, Direction.Down)]
    [TestCase(3, Direction.Right)]
    public void Random_TriesNextInOrderUntilValid(int roll, Direction expected) =>
        Assert.That(GhostSteering.ChooseRandomDirection(_maze, new(6, 5), Direction.Right, roll), Is.EqualTo(expected));

    [Test]
    public void Random_WrapsAroundOrder() =>
        // At (26, 5) Right is a wall, so a Right roll wraps around to Up.
        Assert.That(GhostSteering.ChooseRandomDirection(_maze, new(26, 5), Direction.Up, 3), Is.EqualTo(Direction.Up));

    [Test]
    public void Random_IgnoresNoUpTurnRestriction() =>
        Assert.That(GhostSteering.ChooseRandomDirection(_maze, new(12, 11), Direction.Left, 0), Is.EqualTo(Direction.Up));

    private Direction Choose(TileCoord tile, Direction current, TileCoord target) =>
        GhostSteering.ChooseDirection(_maze, tile, current, target, restrictUpTurns: true);
}
