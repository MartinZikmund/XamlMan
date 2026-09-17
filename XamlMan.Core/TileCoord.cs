namespace XamlMan.Core;

internal readonly record struct TileCoord(int Column, int Row)
{
    public static TileCoord FromPosition(double x, double y) => new(Maze.TileIndex(x), Maze.TileIndex(y));

    public TileCoord Offset(int columns, int rows) => new(Column + columns, Row + rows);

    public TileCoord Neighbor(Direction direction) => new(Column + direction.DeltaX(), Row + direction.DeltaY());

    public int DistanceSquared(TileCoord other)
    {
        int dx = Column - other.Column;
        int dy = Row - other.Row;
        return (dx * dx) + (dy * dy);
    }
}
