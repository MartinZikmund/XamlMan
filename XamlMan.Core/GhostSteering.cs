namespace XamlMan.Core;

internal static class GhostSteering
{
    /// <summary>Picks the candidate direction whose neighbor tile is closest to the target (ties: Up, Left, Down, Right).</summary>
    public static Direction ChooseDirection(Maze maze, TileCoord tile, Direction current, TileCoord target, bool restrictUpTurns)
    {
        Direction best = Direction.None;
        int bestDistance = int.MaxValue;
        foreach (Direction direction in DirectionExtensions.TieBreakOrder)
        {
            if (!IsCandidate(maze, tile, current, direction, restrictUpTurns))
            {
                continue;
            }

            int distance = tile.Neighbor(direction).DistanceSquared(target);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = direction;
            }
        }

        return best == Direction.None ? current.Opposite() : best;
    }

    /// <summary>Frightened steering: starts at the rolled direction (0..3) and walks the tie-break order until valid.</summary>
    public static Direction ChooseRandomDirection(Maze maze, TileCoord tile, Direction current, int roll)
    {
        Direction[] order = DirectionExtensions.TieBreakOrder;
        for (int i = 0; i < order.Length; i++)
        {
            Direction direction = order[(roll + i) % order.Length];
            if (IsCandidate(maze, tile, current, direction, restrictUpTurns: false))
            {
                return direction;
            }
        }

        return current.Opposite();
    }

    private static bool IsCandidate(Maze maze, TileCoord tile, Direction current, Direction direction, bool restrictUpTurns)
    {
        if (current != Direction.None && direction == current.Opposite())
        {
            return false;
        }

        if (restrictUpTurns && direction == Direction.Up && Maze.IsNoUpTurnTile(tile.Column, tile.Row))
        {
            return false;
        }

        TileCoord next = tile.Neighbor(direction);
        return maze.IsWalkableForGhost(next.Column, next.Row);
    }
}
