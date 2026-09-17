namespace XamlMan.Core;

internal static class GhostTargeting
{
    public static readonly TileCoord HouseExitTile = new(13, 11);

    public static TileCoord ScatterTarget(GhostId id) => id switch
    {
        GhostId.Blinky => new(25, -3),
        GhostId.Pinky => new(2, -3),
        GhostId.Inky => new(27, 32),
        _ => new(0, 32),
    };

    public static TileCoord ChaseTarget(GhostId id, TileCoord pacManTile, Direction pacManFacing, TileCoord blinkyTile, TileCoord ghostTile)
    {
        switch (id)
        {
            case GhostId.Blinky:
                return pacManTile;
            case GhostId.Pinky:
                return AheadOf(pacManTile, pacManFacing, 4);
            case GhostId.Inky:
                TileCoord pivot = AheadOf(pacManTile, pacManFacing, 2);
                return new((2 * pivot.Column) - blinkyTile.Column, (2 * pivot.Row) - blinkyTile.Row);
            default:
                return ghostTile.DistanceSquared(pacManTile) >= 64 ? pacManTile : ScatterTarget(GhostId.Clyde);
        }
    }

    /// <summary>Tile <paramref name="tiles"/> ahead of Pac-Man, including the arcade overflow bug when facing up.</summary>
    private static TileCoord AheadOf(TileCoord tile, Direction facing, int tiles) => facing == Direction.Up
        ? tile.Offset(-tiles, -tiles)
        : tile.Offset(facing.DeltaX() * tiles, facing.DeltaY() * tiles);
}
