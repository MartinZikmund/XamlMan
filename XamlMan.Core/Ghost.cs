namespace XamlMan.Core;

public enum GhostState
{
    InHouse,
    Leaving,
    Active,
    Eyes,
    Entering,
}

public sealed class Ghost
{
    public const double HouseExitX = 112;
    public const double HouseExitY = 92;
    public const double HouseCenterY = 116;

    private const double HouseDoorTop = 12 * Maze.TileSize;
    private const double BobAmplitude = 4;
    private const double Epsilon = 1e-9;

    private Direction _arrivalDirection;
    private Direction _decidedDirection;
    private bool _flashWhite;

    internal Ghost(GhostId id)
    {
        Id = id;
        Reset();
    }

    public GhostId Id { get; }

    public double X { get; private set; }

    public double Y { get; private set; }

    public Direction Facing { get; private set; }

    public GhostLook Look => State is GhostState.Eyes or GhostState.Entering
        ? GhostLook.Eyes
        : IsFrightened
            ? (_flashWhite ? GhostLook.FrightenedFlash : GhostLook.Frightened)
            : GhostLook.Normal;

    public bool IsVisible { get; internal set; }

    public GhostState State { get; private set; }

    internal bool IsFrightened { get; private set; }

    internal TileCoord Tile => new(Maze.WrapColumn(Maze.TileIndex(X)), Maze.TileIndex(Y));

    internal bool IsInHouse => State == GhostState.InHouse;

    /// <summary>Active ghosts, and leaving ghosts once they are above the door (spec 7.5).</summary>
    internal bool CanCollideWithPacMan => State switch
    {
        GhostState.Active => true,
        GhostState.Leaving => Y < HouseDoorTop,
        _ => false,
    };

    internal void Reset()
    {
        IsFrightened = false;
        _flashWhite = false;
        IsVisible = true;
        (X, Y, State, Facing) = Id switch
        {
            GhostId.Blinky => (HouseExitX, HouseExitY, GhostState.Active, Direction.Left),
            GhostId.Pinky => (HouseExitX, HouseCenterY, GhostState.InHouse, Direction.Down),
            GhostId.Inky => (HouseExitX - 16, HouseCenterY, GhostState.InHouse, Direction.Up),
            _ => (HouseExitX + 16, HouseCenterY, GhostState.InHouse, Direction.Up),
        };
        _arrivalDirection = Facing;
        _decidedDirection = Facing;
    }

    /// <summary>Test hook: puts the ghost in the maze as an active ghost.</summary>
    internal void PlaceActive(double x, double y, Direction facing)
    {
        X = x;
        Y = y;
        Facing = facing;
        _arrivalDirection = facing;
        _decidedDirection = facing;
        State = GhostState.Active;
    }

    internal void StartLeaving()
    {
        if (State == GhostState.InHouse)
        {
            State = GhostState.Leaving;
        }
    }

    internal void Frighten()
    {
        if (State is not (GhostState.Eyes or GhostState.Entering))
        {
            IsFrightened = true;
        }
    }

    internal void EndFright()
    {
        IsFrightened = false;
        _flashWhite = false;
    }

    internal void SetFlash(bool white) => _flashWhite = white;

    internal void BecomeEyes()
    {
        IsFrightened = false;
        _flashWhite = false;

        // A leaving ghost is already on the exit column, so its eyes go straight back down.
        State = State == GhostState.Leaving ? GhostState.Entering : GhostState.Eyes;
    }

    /// <summary>Forced reversal; only ghosts roaming the maze (not eyes, not in the house) reverse.</summary>
    internal bool Reverse()
    {
        if (State != GhostState.Active)
        {
            return false;
        }

        if (AlongAxisOffset() is > -Epsilon and < Epsilon)
        {
            // At a tile center the next direction was already chosen: toggle between heading back and that choice.
            Direction back = _arrivalDirection.Opposite();
            Facing = Facing == back ? _decidedDirection : back;
        }
        else
        {
            Facing = Facing.Opposite();
        }

        return true;
    }

    /// <summary>Advances one tick. <paramref name="target"/> is used by active (non-frightened) ghosts and eyes.</summary>
    internal void Update(Maze maze, double step, TileCoord target, bool restrictUpTurns, GameRandom random)
    {
        switch (State)
        {
            case GhostState.InHouse:
                Bob(step);
                break;
            case GhostState.Leaving:
                Leave(step);
                break;
            case GhostState.Entering:
                Enter(step);
                break;
            default:
                Roam(maze, step, target, restrictUpTurns, random);
                break;
        }
    }

    private void Bob(double step)
    {
        if (Facing is not (Direction.Up or Direction.Down))
        {
            Facing = Direction.Up;
        }

        double limit = Facing == Direction.Up ? HouseCenterY - BobAmplitude : HouseCenterY + BobAmplitude;
        Y = MoveToward(Y, limit, step);
        if (Math.Abs(Y - limit) < Epsilon)
        {
            Y = limit;
            Facing = Facing.Opposite();
        }
    }

    private void Leave(double step)
    {
        if (X != HouseExitX)
        {
            Facing = X < HouseExitX ? Direction.Right : Direction.Left;
            X = MoveToward(X, HouseExitX, step);
            return;
        }

        Facing = Direction.Up;
        Y = MoveToward(Y, HouseExitY, step);
        if (Y == HouseExitY)
        {
            State = GhostState.Active;
            Facing = Direction.Left;
            _arrivalDirection = Direction.Left;
            _decidedDirection = Direction.Left;
        }
    }

    private void Enter(double step)
    {
        X = HouseExitX;
        Facing = Direction.Down;
        Y = MoveToward(Y, HouseCenterY, step);
        if (Y == HouseCenterY)
        {
            IsFrightened = false;
            State = GhostState.Leaving;
        }
    }

    private void Roam(Maze maze, double step, TileCoord target, bool restrictUpTurns, GameRandom random)
    {
        double remaining = step;
        while (remaining > Epsilon)
        {
            int column = Maze.TileIndex(X);
            int row = Maze.TileIndex(Y);
            double centerX = Maze.TileCenter(column);
            double centerY = Maze.TileCenter(row);
            int dx = Facing.DeltaX();
            int dy = Facing.DeltaY();
            double along = ((X - centerX) * dx) + ((Y - centerY) * dy);

            double distance;
            double destination;
            if (along < -Epsilon)
            {
                distance = -along;
                destination = dx != 0 ? centerX : centerY;
            }
            else
            {
                distance = Maze.TileSize - along;
                destination = dx != 0 ? centerX + (Maze.TileSize * dx) : centerY + (Maze.TileSize * dy);
            }

            bool atHouseExit = false;
            if (State == GhostState.Eyes && dx != 0 && Math.Abs(Y - HouseExitY) < Epsilon)
            {
                double toExit = (HouseExitX - X) * dx;
                if (toExit > -Epsilon && toExit <= distance)
                {
                    distance = Math.Max(0, toExit);
                    destination = HouseExitX;
                    atHouseExit = true;
                }
            }

            bool arrives = remaining >= distance - Epsilon;
            double move = arrives ? distance : remaining;
            if (dx != 0)
            {
                X = PacMan.WrapX(arrives ? destination : X + (dx * move));
            }
            else
            {
                Y = arrives ? destination : Y + (dy * move);
            }

            remaining -= move;
            if (!arrives)
            {
                return;
            }

            if (atHouseExit)
            {
                X = HouseExitX;
                Y = HouseExitY;
                Facing = Direction.Down;
                State = GhostState.Entering;
                return;
            }

            _arrivalDirection = Facing;
            _decidedDirection = IsFrightened && State == GhostState.Active
                ? GhostSteering.ChooseRandomDirection(maze, Tile, Facing, random.Next(4))
                : GhostSteering.ChooseDirection(maze, Tile, Facing, target, restrictUpTurns && State == GhostState.Active);
            Facing = _decidedDirection;
        }
    }

    private double AlongAxisOffset()
    {
        double centerX = Maze.TileCenter(Maze.TileIndex(X));
        double centerY = Maze.TileCenter(Maze.TileIndex(Y));
        return ((X - centerX) * Facing.DeltaX()) + ((Y - centerY) * Facing.DeltaY());
    }

    private static double MoveToward(double value, double target, double amount) =>
        value < target ? Math.Min(target, value + amount) : Math.Max(target, value - amount);
}
