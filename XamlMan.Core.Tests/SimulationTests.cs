namespace XamlMan.Core.Tests;

/// <summary>Long-running autopilot games that check engine invariants on every tick.</summary>
public class SimulationTests
{
    private static readonly Direction[] s_directions = [Direction.Up, Direction.Left, Direction.Down, Direction.Right];

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void RandomAutopilot_PlaysFullGames_WithoutBreakingInvariants(int seed)
    {
        Game game = new(seed);
        RandomAutopilot autopilot = new(seed * 31);

        SimulationStats stats = Play(game, autopilot.Decide, games: 8, maxTicksPerGame: 60_000);

        Assert.That(stats.GamesOver, Is.EqualTo(8));
        Assert.That(stats.Ticks, Is.GreaterThan(10_000));
        TestContext.Out.WriteLine($"seed {seed}: {stats.Ticks} ticks, {stats.LevelsCompleted} levels, best score {stats.BestScore}");
    }

    [TestCase(11)]
    [TestCase(12)]
    [TestCase(13)]
    public void GreedyAutopilot_PlaysFullGames_WithoutBreakingInvariants(int seed)
    {
        Game game = new(seed);
        GreedyAutopilot autopilot = new(seed);

        SimulationStats stats = Play(game, autopilot.Decide, games: 2, maxTicksPerGame: 150_000);

        Assert.That(stats.GamesOver, Is.EqualTo(2));
        Assert.That(stats.Ticks, Is.GreaterThan(10_000));
        TestContext.Out.WriteLine($"seed {seed}: {stats.Ticks} ticks, {stats.LevelsCompleted} levels, best score {stats.BestScore}");
    }

    [Test]
    public void GreedyAutopilot_WithFewDotsPerLevel_CompletesLevels()
    {
        Game game = new(2024);
        GreedyAutopilot autopilot = new(2024);

        // Test hook: thin the maze at the start of every level so levels are short.
        SimulationStats stats = Play(game, autopilot.Decide, games: 2, maxTicksPerGame: 150_000, onLevelStarted: g => g.Maze.ClearDotsExcept(30));

        Assert.That(stats.GamesOver, Is.EqualTo(2));
        Assert.That(stats.LevelsCompleted, Is.GreaterThanOrEqualTo(1));
        Assert.That(stats.MaxLevel, Is.GreaterThanOrEqualTo(2));
        TestContext.Out.WriteLine($"{stats.Ticks} ticks, {stats.LevelsCompleted} levels, max level {stats.MaxLevel}");
    }

    private static SimulationStats Play(Game game, Func<Game, Direction> autopilot, int games, int maxTicksPerGame, Action<Game>? onLevelStarted = null)
    {
        SimulationStats stats = new();
        for (int g = 0; g < games; g++)
        {
            game.StartNewGame();
            onLevelStarted?.Invoke(game);
            int lastScore = 0;
            int lastLevel = game.Level;
            int[] ticksReturningHome = new int[4];
            int[] ticksLeaving = new int[4];

            for (int tick = 0; tick < maxTicksPerGame; tick++)
            {
                game.SetDesiredDirection(autopilot(game));
                game.Tick();
                stats.Ticks++;

                foreach (GameEvent gameEvent in game.Events)
                {
                    if (gameEvent is LevelCompleted)
                    {
                        stats.LevelsCompleted++;
                    }
                    else if (gameEvent is LevelStarted && game.Level > 1)
                    {
                        onLevelStarted?.Invoke(game);
                    }
                }

                string? failure = FindInvariantViolation(game)
                    ?? FindStuckGhost(game, ticksReturningHome, ticksLeaving)
                    ?? (game.Score < lastScore ? "score decreased" : null)
                    ?? (game.Level < lastLevel ? "level decreased" : null)
                    ?? (game.HighScore < game.Score ? "high score below score" : null);
                if (failure is not null)
                {
                    Assert.Fail($"{failure}; game {g}, tick {tick}: {GameTests.Snapshot(game)}");
                }

                lastScore = game.Score;
                lastLevel = game.Level;
                stats.MaxLevel = Math.Max(stats.MaxLevel, game.Level);
                stats.BestScore = Math.Max(stats.BestScore, game.Score);

                if (game.Phase == GamePhase.GameOver)
                {
                    stats.GamesOver++;
                    break;
                }
            }
        }

        return stats;
    }

    private static string? FindInvariantViolation(Game game)
    {
        Maze maze = game.Maze;
        PacMan pacMan = game.PacMan;
        if (!IsInBounds(pacMan.X, pacMan.Y))
        {
            return $"Pac-Man out of bounds ({pacMan.X}, {pacMan.Y})";
        }

        TileCoord pacManTile = pacMan.Tile;
        if (!maze.IsWalkableForPacMan(pacManTile.Column, pacManTile.Row))
        {
            return $"Pac-Man on non-walkable tile {pacManTile}";
        }

        if (pacManTile.Row is >= 13 and <= 15 && pacManTile.Column is >= 11 and <= 16)
        {
            return "Pac-Man inside the ghost house";
        }

        foreach (Ghost ghost in game.Ghosts)
        {
            if (!IsInBounds(ghost.X, ghost.Y))
            {
                return $"{ghost.Id} out of bounds ({ghost.X}, {ghost.Y})";
            }

            TileCoord tile = ghost.Tile;
            TileKind kind = maze.GetTile(tile.Column, tile.Row);
            if (kind == TileKind.Wall)
            {
                return $"{ghost.Id} ({ghost.State}) inside a wall at {tile}";
            }

            if (kind == TileKind.Door && ghost.State is not (GhostState.Leaving or GhostState.Entering or GhostState.Eyes))
            {
                return $"{ghost.Id} ({ghost.State}) on the door at {tile}";
            }

            if (ghost.State == GhostState.InHouse && (tile.Row is < 13 or > 15 || tile.Column is < 11 or > 16))
            {
                return $"{ghost.Id} in house state outside the house at {tile}";
            }
        }

        return null;
    }

    /// <summary>Eyes must make it home and leaving ghosts must make it out in bounded time.</summary>
    private static string? FindStuckGhost(Game game, int[] ticksReturningHome, int[] ticksLeaving)
    {
        if (game.Phase != GamePhase.Playing)
        {
            return null;
        }

        foreach (Ghost ghost in game.Ghosts)
        {
            int id = (int)ghost.Id;
            ticksReturningHome[id] = ghost.State is GhostState.Eyes or GhostState.Entering ? ticksReturningHome[id] + 1 : 0;
            ticksLeaving[id] = ghost.State == GhostState.Leaving ? ticksLeaving[id] + 1 : 0;
            if (ticksReturningHome[id] > 1200)
            {
                return $"{ghost.Id} eyes did not reach the house";
            }

            if (ticksLeaving[id] > 300)
            {
                return $"{ghost.Id} did not finish leaving the house";
            }
        }

        return null;
    }

    private static bool IsInBounds(double x, double y) => x >= 0 && x < Maze.Width && y >= 0 && y < Maze.Height;

    private static int Index(TileCoord tile) => (tile.Row * Maze.Columns) + tile.Column;

    private static bool TryStep(Maze maze, TileCoord tile, Direction direction, out TileCoord next)
    {
        next = new TileCoord(Maze.WrapColumn(tile.Column + direction.DeltaX()), tile.Row + direction.DeltaY());
        if (tile.Row != Maze.TunnelRow && (tile.Column + direction.DeltaX()) is < 0 or >= Maze.Columns)
        {
            return false;
        }

        return maze.IsWalkableForPacMan(next.Column, next.Row);
    }

    private sealed class SimulationStats
    {
        public long Ticks { get; set; }
        public int GamesOver { get; set; }
        public int LevelsCompleted { get; set; }
        public int MaxLevel { get; set; }
        public int BestScore { get; set; }
    }

    /// <summary>Picks a random open direction whenever Pac-Man enters a new tile or stops.</summary>
    private sealed class RandomAutopilot(int seed)
    {
        private readonly GameRandom _random = new(seed);
        private TileCoord _lastTile = new(-1, -1);
        private Direction _current = Direction.Left;

        public Direction Decide(Game game)
        {
            TileCoord tile = game.PacMan.Tile;
            if (tile == _lastTile && game.PacMan.IsMoving)
            {
                return _current;
            }

            _lastTile = tile;
            Span<Direction> options = stackalloc Direction[4];
            int count = 0;
            foreach (Direction direction in s_directions)
            {
                if (direction != game.PacMan.Facing.Opposite() && TryStep(game.Maze, tile, direction, out _))
                {
                    options[count++] = direction;
                }
            }

            _current = count == 0 ? game.PacMan.Facing.Opposite() : options[_random.Next(count)];
            return _current;
        }
    }

    /// <summary>Breadth-first search to the nearest dot while steering clear of dangerous ghosts.</summary>
    private sealed class GreedyAutopilot(int seed)
    {
        private const int DangerRadius = 3;

        private readonly GameRandom _random = new(seed);
        private readonly int[] _danger = new int[Maze.Columns * Maze.Rows];
        private readonly int[] _visitStamp = new int[Maze.Columns * Maze.Rows];
        private readonly Direction[] _firstStep = new Direction[Maze.Columns * Maze.Rows];
        private readonly Queue<TileCoord> _queue = new();
        private int _stamp;

        public Direction Decide(Game game)
        {
            if (game.Phase != GamePhase.Playing)
            {
                return Direction.None;
            }

            Maze maze = game.Maze;
            TileCoord start = game.PacMan.Tile;
            _stamp++;
            MarkDanger(game);

            _queue.Clear();
            _visitStamp[Index(start)] = _stamp;
            _queue.Enqueue(start);
            Direction fallback = Direction.None;
            while (_queue.Count > 0)
            {
                TileCoord tile = _queue.Dequeue();
                if (tile != start && IsGoal(game, tile))
                {
                    return _firstStep[Index(tile)];
                }

                int offset = _random.Next(4);
                for (int i = 0; i < 4; i++)
                {
                    Direction direction = s_directions[(offset + i) % 4];
                    if (!TryStep(maze, tile, direction, out TileCoord next) || _visitStamp[Index(next)] == _stamp)
                    {
                        continue;
                    }

                    if (_danger[Index(next)] == _stamp)
                    {
                        continue;
                    }

                    _visitStamp[Index(next)] = _stamp;
                    _firstStep[Index(next)] = tile == start ? direction : _firstStep[Index(tile)];
                    if (fallback == Direction.None)
                    {
                        fallback = _firstStep[Index(next)];
                    }

                    _queue.Enqueue(next);
                }
            }

            return fallback != Direction.None ? fallback : Flee(game, start);
        }

        private static bool IsGoal(Game game, TileCoord tile)
        {
            TileKind kind = game.Maze.GetTile(tile.Column, tile.Row);
            if (kind is TileKind.Dot or TileKind.Energizer)
            {
                return true;
            }

            foreach (Ghost ghost in game.Ghosts)
            {
                if (ghost.State == GhostState.Active && ghost.Look != GhostLook.Normal && ghost.Tile == tile)
                {
                    return true;
                }
            }

            return false;
        }

        private void MarkDanger(Game game)
        {
            foreach (Ghost ghost in game.Ghosts)
            {
                if (ghost.State is not (GhostState.Active or GhostState.Leaving) || ghost.Look != GhostLook.Normal)
                {
                    continue;
                }

                TileCoord center = ghost.Tile;
                for (int dy = -DangerRadius; dy <= DangerRadius; dy++)
                {
                    for (int dx = -DangerRadius; dx <= DangerRadius; dx++)
                    {
                        int row = center.Row + dy;
                        if (Math.Abs(dx) + Math.Abs(dy) > DangerRadius || row is < 0 or >= Maze.Rows)
                        {
                            continue;
                        }

                        _danger[(row * Maze.Columns) + Maze.WrapColumn(center.Column + dx)] = _stamp;
                    }
                }
            }
        }

        private Direction Flee(Game game, TileCoord start)
        {
            Direction best = game.PacMan.Facing;
            int bestDistance = -1;
            foreach (Direction direction in s_directions)
            {
                if (!TryStep(game.Maze, start, direction, out TileCoord next))
                {
                    continue;
                }

                int nearest = int.MaxValue;
                foreach (Ghost ghost in game.Ghosts)
                {
                    if (ghost.State == GhostState.Active && ghost.Look == GhostLook.Normal)
                    {
                        nearest = Math.Min(nearest, next.DistanceSquared(ghost.Tile));
                    }
                }

                if (nearest > bestDistance)
                {
                    bestDistance = nearest;
                    best = direction;
                }
            }

            return best;
        }
    }
}
