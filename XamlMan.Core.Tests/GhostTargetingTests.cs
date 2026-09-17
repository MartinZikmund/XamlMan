namespace XamlMan.Core.Tests;

public class GhostTargetingTests
{
    private static readonly TileCoord s_pacMan = new(10, 20);

    [TestCase(GhostId.Blinky, 25, -3)]
    [TestCase(GhostId.Pinky, 2, -3)]
    [TestCase(GhostId.Inky, 27, 32)]
    [TestCase(GhostId.Clyde, 0, 32)]
    public void ScatterTargets(GhostId ghost, int column, int row) =>
        Assert.That(GhostTargeting.ScatterTarget(ghost), Is.EqualTo(new TileCoord(column, row)));

    [Test]
    public void EyesTarget_IsHouseExit() => Assert.That(GhostTargeting.HouseExitTile, Is.EqualTo(new TileCoord(13, 11)));

    [TestCase(Direction.Left)]
    [TestCase(Direction.Up)]
    public void Blinky_ChasesPacManTile(Direction facing) =>
        Assert.That(Chase(GhostId.Blinky, facing, blinky: new(1, 1), ghost: new(1, 1)), Is.EqualTo(s_pacMan));

    [TestCase(Direction.Left, 6, 20)]
    [TestCase(Direction.Right, 14, 20)]
    [TestCase(Direction.Down, 10, 24)]
    [TestCase(Direction.Up, 6, 16)]
    public void Pinky_TargetsFourTilesAhead_WithUpOverflowBug(Direction facing, int column, int row) =>
        Assert.That(Chase(GhostId.Pinky, facing, blinky: new(1, 1), ghost: new(13, 14)), Is.EqualTo(new TileCoord(column, row)));

    [Test]
    public void Inky_DoublesVectorFromBlinkyToTwoTilesAhead() =>
        Assert.That(Chase(GhostId.Inky, Direction.Right, blinky: new(10, 10), ghost: new(0, 0)), Is.EqualTo(new TileCoord(14, 30)));

    [Test]
    public void Inky_FacingUp_UsesTwoUpAndTwoLeftPivot() =>
        Assert.That(Chase(GhostId.Inky, Direction.Up, blinky: new(5, 15), ghost: new(0, 0)), Is.EqualTo(new TileCoord(11, 21)));

    [Test]
    public void Inky_FacingLeft() =>
        Assert.That(Chase(GhostId.Inky, Direction.Left, blinky: new(20, 20), ghost: new(0, 0)), Is.EqualTo(new TileCoord(-4, 20)));

    [TestCase(10, 12, true)]
    [TestCase(16, 26, true)]
    [TestCase(10, 13, false)]
    [TestCase(15, 15, false)]
    [TestCase(10, 20, false)]
    public void Clyde_ChasesOnlyWhenAtLeastEightTilesAway(int column, int row, bool chases)
    {
        TileCoord target = Chase(GhostId.Clyde, Direction.Left, blinky: new(1, 1), ghost: new(column, row));
        Assert.That(target, Is.EqualTo(chases ? s_pacMan : new TileCoord(0, 32)));
    }

    [Test]
    public void TileCoord_DistanceSquared() =>
        Assert.That(new TileCoord(1, 2).DistanceSquared(new TileCoord(4, -2)), Is.EqualTo(25));

    private static TileCoord Chase(GhostId id, Direction facing, TileCoord blinky, TileCoord ghost) =>
        GhostTargeting.ChaseTarget(id, s_pacMan, facing, blinky, ghost);
}
