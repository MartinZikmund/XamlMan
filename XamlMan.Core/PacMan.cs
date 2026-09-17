namespace XamlMan.Core;

public sealed class PacMan
{
    public const double StartX = 112;
    public const double StartY = 188;

    private const double CornerWindow = 4;
    private const double Epsilon = 1e-9;

    internal PacMan()
    {
        Reset();
    }

    public double X { get; private set; }

    public double Y { get; private set; }

    public Direction Facing { get; private set; }

    public bool IsMoving { get; private set; }

    public bool IsVisible { get; internal set; }

    /// <summary>0 when alive, 0..1 during the death animation.</summary>
    public double DeathProgress { get; internal set; }

    /// <summary>Total pixels moved; drives the chomp animation.</summary>
    public double DistanceTravelled { get; private set; }

    internal Direction DesiredDirection { get; set; }

    internal int PauseTicks { get; private set; }

    internal TileCoord Tile => new(Maze.WrapColumn(Maze.TileIndex(X)), Maze.TileIndex(Y));

    /// <summary>Start-of-life state: at the start position, facing and moving left. The desired direction persists.</summary>
    internal void Reset()
    {
        X = StartX;
        Y = StartY;
        Facing = Direction.Left;
        IsMoving = true;
        IsVisible = true;
        DeathProgress = 0;
        PauseTicks = 0;
    }

    internal void PlaceAt(double x, double y, Direction facing, bool moving)
    {
        X = x;
        Y = y;
        Facing = facing;
        IsMoving = moving;
        PauseTicks = 0;
    }

    internal void Pause(int ticks) => PauseTicks = Math.Max(PauseTicks, ticks);

    /// <summary>Advances one tick by <paramref name="step"/> pixels, splitting the step at tile centers.</summary>
    internal void Update(Maze maze, double step)
    {
        if (PauseTicks > 0)
        {
            PauseTicks--;
            return;
        }

        double remaining = step;
        while (true)
        {
            ApplyDesiredDirection(maze);
            if (!IsMoving)
            {
                return;
            }

            int column = Maze.TileIndex(X);
            int row = Maze.TileIndex(Y);
            double centerX = Maze.TileCenter(column);
            double centerY = Maze.TileCenter(row);
            int dx = Facing.DeltaX();
            int dy = Facing.DeltaY();
            double along = ((X - centerX) * dx) + ((Y - centerY) * dy);

            double distance;
            double target;
            if (along < -Epsilon)
            {
                distance = -along;
                target = dx != 0 ? centerX : centerY;
            }
            else
            {
                if (along <= Epsilon && !maze.IsWalkableForPacMan(column + dx, row + dy))
                {
                    X = centerX;
                    Y = centerY;
                    IsMoving = false;
                    return;
                }

                distance = Maze.TileSize - along;
                target = dx != 0 ? centerX + (Maze.TileSize * dx) : centerY + (Maze.TileSize * dy);
            }

            if (remaining <= Epsilon)
            {
                return;
            }

            bool reachesCenter = remaining >= distance - Epsilon;
            double move = reachesCenter ? distance : remaining;
            if (dx != 0)
            {
                X = reachesCenter ? target : X + (dx * move);
                Y = MoveToward(Y, centerY, move);
            }
            else
            {
                Y = reachesCenter ? target : Y + (dy * move);
                X = MoveToward(X, centerX, move);
            }

            X = WrapX(X);
            DistanceTravelled += move;
            remaining = Math.Max(0, remaining - move);
            if (!reachesCenter)
            {
                return;
            }
        }
    }

    private void ApplyDesiredDirection(Maze maze)
    {
        Direction desired = DesiredDirection;
        if (desired == Direction.None || (desired == Facing && IsMoving))
        {
            return;
        }

        int column = Maze.TileIndex(X);
        int row = Maze.TileIndex(Y);
        bool neighborWalkable = maze.IsWalkableForPacMan(column + desired.DeltaX(), row + desired.DeltaY());

        if (!IsMoving)
        {
            if (neighborWalkable)
            {
                Facing = desired;
                IsMoving = true;
            }

            return;
        }

        double along = ((X - Maze.TileCenter(column)) * Facing.DeltaX()) + ((Y - Maze.TileCenter(row)) * Facing.DeltaY());
        if (desired == Facing.Opposite())
        {
            // Past the center, reversing heads back to it; otherwise the tile behind must be open.
            if (along > Epsilon || neighborWalkable)
            {
                Facing = desired;
            }

            return;
        }

        if (Math.Abs(along) <= CornerWindow && neighborWalkable)
        {
            Facing = desired;
        }
    }

    internal static double WrapX(double x)
    {
        if (x < 0)
        {
            x += Maze.Width;
            return x >= Maze.Width ? 0 : x;
        }

        return x >= Maze.Width ? x - Maze.Width : x;
    }

    private static double MoveToward(double value, double target, double amount) =>
        value < target ? Math.Min(target, value + amount) : Math.Max(target, value - amount);
}
