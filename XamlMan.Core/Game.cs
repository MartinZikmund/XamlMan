namespace XamlMan.Core;

public sealed class Game
{
    public const int TicksPerSecond = LevelTable.TicksPerSecond;

    /// <summary>
    /// The most ticks a frame loop should run to catch up: a quarter of a second, so the game keeps real-time speed
    /// down to 4 fps, while a longer stall is dropped instead of spiralling.
    /// </summary>
    public const int MaxTicksPerFrame = TicksPerSecond / 4;

    public const int StartingLivesInReserve = 2;
    public const int ExtraLifeScore = 10_000;
    public const int DotPoints = 10;
    public const int EnergizerPoints = 50;

    private const int NewGameReadyTicks = 3 * TicksPerSecond;
    private const int ReadyTicks = 2 * TicksPerSecond;
    private const int GhostEatenTicks = 1 * TicksPerSecond;
    private const int DyingFreezeTicks = 1 * TicksPerSecond;
    private const int DyingAloneTicks = 1 * TicksPerSecond;
    private const int DeathAnimationTicks = 90;
    private const int DeathHoldTicks = 30;
    private const int LevelCompleteFreezeTicks = 1 * TicksPerSecond;
    private const int MazeFlashTicks = 2 * TicksPerSecond;
    private const int MazeFlashToggleTicks = 12;
    private const int FruitPopupTicks = 2 * TicksPerSecond;
    private const int DotPauseTicks = 1;
    private const int EnergizerPauseTicks = 3;
    private const int MaxLevelFruits = 7;
    private const double EyesSpeed = 1.5;
    private const double HouseSpeedFactor = 0.5;

    private static readonly ExtraLifeAwarded s_extraLifeAwarded = new();
    private static readonly PacManDied s_pacManDied = new();
    private static readonly GameOverEvent s_gameOver = new();

    private readonly GameRandom _random;
    private readonly Ghost[] _ghosts;
    private readonly List<GameEvent> _events = new();
    private readonly List<FruitKind> _levelFruits = new();

    private LevelData _levelData = LevelTable.Get(1);
    private int _phaseTicks;
    private int _readyTicks;
    private int _popupTicks;
    private Ghost? _eatenGhost;
    private bool _extraLifeAwarded;
    private bool _elroySuspended;
    private bool _levelStartedPending;
    private bool _inTick;

    public Game(int seed = 1980, int highScore = 0)
    {
        _random = new GameRandom(seed);
        HighScore = highScore;
        Maze = new Maze();
        PacMan = new PacMan();
        _ghosts = [new Ghost(GhostId.Blinky), new Ghost(GhostId.Pinky), new Ghost(GhostId.Inky), new Ghost(GhostId.Clyde)];
        HouseRelease = new HouseReleaseController(id => _ghosts[(int)id].IsInHouse);
        Fruits = new FruitController(_random);

        HouseRelease.StartLevel(_levelData);
        ResetActors();
        SetActorsVisible(false);
        Phase = GamePhase.Attract;
    }

    public GamePhase Phase { get; private set; }

    public int Score { get; private set; }

    public int HighScore { get; private set; }

    /// <summary>1-based level number.</summary>
    public int Level { get; private set; } = 1;

    public int LivesInReserve { get; private set; }

    public Maze Maze { get; }

    public PacMan PacMan { get; }

    /// <summary>Ordered Blinky, Pinky, Inky, Clyde.</summary>
    public IReadOnlyList<Ghost> Ghosts => _ghosts;

    public Fruit? ActiveFruit => Fruits.ActiveFruit;

    public ScorePopup? ActivePopup { get; private set; }

    /// <summary>Fruits of up to the last 7 levels, oldest first.</summary>
    public IReadOnlyList<FruitKind> LevelFruits => _levelFruits;

    public bool MazeFlashOn { get; private set; }

    public bool IsReadyTextVisible => Phase == GamePhase.Ready;

    public bool IsGameOverTextVisible => Phase == GamePhase.GameOver;

    /// <summary>Events raised during the last <see cref="Tick"/>; cleared at the start of each tick.</summary>
    public IReadOnlyList<GameEvent> Events => _events;

    public long TickCount { get; private set; }

    internal ModeScheduler Modes { get; } = new();

    internal FrightController Fright { get; } = new();

    internal HouseReleaseController HouseRelease { get; }

    internal FruitController Fruits { get; }

    internal int ElroyLevel
    {
        get
        {
            if (_elroySuspended)
            {
                return 0;
            }

            int remaining = Maze.DotsRemaining;
            return remaining <= _levelData.Elroy2Dots ? 2 : remaining <= _levelData.Elroy1Dots ? 1 : 0;
        }
    }

    internal double PacManSpeed =>
        (Fright.IsActive ? _levelData.PacManFrightSpeed : _levelData.PacManSpeed) * LevelTable.FullSpeedPixelsPerTick;

    public void StartNewGame() => StartNewGame(1);

    /// <summary>Starts a new game at the given level (level 1 for normal play; other levels are a test hook).</summary>
    internal void StartNewGame(int level)
    {
        _events.Clear();
        Score = 0;
        LivesInReserve = StartingLivesInReserve;
        _extraLifeAwarded = false;
        StartLevel(level);
        ResetActors();
        EnterReady(NewGameReadyTicks);
    }

    public void SetDesiredDirection(Direction direction) => PacMan.DesiredDirection = direction;

    public void Tick()
    {
        _events.Clear();
        TickCount++;
        _inTick = true;
        if (_levelStartedPending)
        {
            _levelStartedPending = false;
            _events.Add(new LevelStarted(Level));
        }

        switch (Phase)
        {
            case GamePhase.Ready:
                if (++_phaseTicks >= _readyTicks)
                {
                    Phase = GamePhase.Playing;
                    _phaseTicks = 0;
                }

                break;
            case GamePhase.Playing:
                TickPlaying();
                break;
            case GamePhase.GhostEaten:
                TickGhostEaten();
                break;
            case GamePhase.Dying:
                TickDying();
                break;
            case GamePhase.LevelComplete:
                TickLevelComplete();
                break;
        }

        _inTick = false;
    }

    internal void SetScoreForTest(int score) => Score = score;

    internal void SetLivesInReserveForTest(int lives) => LivesInReserve = lives;

    internal double SpeedFor(Ghost ghost)
    {
        double speed;
        switch (ghost.State)
        {
            case GhostState.Eyes or GhostState.Entering:
                speed = EyesSpeed;
                break;
            case GhostState.InHouse or GhostState.Leaving:
                speed = _levelData.GhostSpeed * HouseSpeedFactor;
                break;
            default:
                TileCoord tile = ghost.Tile;
                if (Maze.IsTunnelSlow(tile.Column, tile.Row))
                {
                    speed = _levelData.GhostTunnelSpeed;
                }
                else if (ghost.IsFrightened)
                {
                    speed = _levelData.GhostFrightSpeed;
                }
                else if (ghost.Id == GhostId.Blinky && ElroyLevel > 0)
                {
                    speed = ElroyLevel == 2 ? _levelData.Elroy2Speed : _levelData.Elroy1Speed;
                }
                else
                {
                    speed = _levelData.GhostSpeed;
                }

                break;
        }

        return speed * LevelTable.FullSpeedPixelsPerTick;
    }

    internal TileCoord TargetFor(Ghost ghost)
    {
        if (ghost.State is GhostState.Eyes or GhostState.Entering)
        {
            return GhostTargeting.HouseExitTile;
        }

        bool elroyChases = ghost.Id == GhostId.Blinky && ElroyLevel > 0;
        if (Modes.Mode == GhostMode.Scatter && !elroyChases)
        {
            return GhostTargeting.ScatterTarget(ghost.Id);
        }

        return GhostTargeting.ChaseTarget(ghost.Id, PacMan.Tile, PacMan.Facing, _ghosts[(int)GhostId.Blinky].Tile, ghost.Tile);
    }

    private void TickPlaying()
    {
        AdvanceTimers();
        PacMan.Update(Maze, PacManSpeed);

        TileCoord pacManTile = PacMan.Tile;
        TileKind eaten = Maze.TryEat(pacManTile.Column, pacManTile.Row);
        if (eaten != TileKind.Empty)
        {
            OnDotEaten(eaten, pacManTile);
            if (Maze.DotsRemaining == 0)
            {
                EnterLevelComplete();
                return;
            }
        }

        if (Fruits.TryEat(pacManTile) is { } fruit)
        {
            AddScore(fruit.Points);
            _events.Add(new FruitEaten(fruit.Kind, fruit.Points));
            ActivePopup = new ScorePopup(fruit.Points, fruit.X, fruit.Y);
            _popupTicks = FruitPopupTicks;
        }

        if (CheckCollisions())
        {
            return;
        }

        if (Modes.Tick(Fright.IsActive))
        {
            ReverseGhosts();
        }

        if (HouseRelease.TryRelease() is { } released)
        {
            _ghosts[(int)released].StartLeaving();
        }

        bool flashWhite = Fright.IsFlashWhite;
        foreach (Ghost ghost in _ghosts)
        {
            ghost.SetFlash(flashWhite);
            ghost.Update(Maze, SpeedFor(ghost), TargetFor(ghost), restrictUpTurns: !ghost.IsFrightened, _random);
        }

        if (_elroySuspended && _ghosts[(int)GhostId.Clyde].State == GhostState.Active)
        {
            _elroySuspended = false;
        }

        CheckCollisions();
    }

    /// <summary>
    /// Timers advance before anything is eaten, so a timer started or reset during this tick keeps its full length.
    /// </summary>
    private void AdvanceTimers()
    {
        if (_popupTicks > 0 && --_popupTicks == 0)
        {
            ActivePopup = null;
        }

        if (Fright.Tick())
        {
            foreach (Ghost ghost in _ghosts)
            {
                ghost.EndFright();
            }
        }

        Fruits.Tick();
        HouseRelease.TickStarvationTimer();
    }

    private void OnDotEaten(TileKind eaten, TileCoord tile)
    {
        if (eaten == TileKind.Dot)
        {
            AddScore(DotPoints);
            _events.Add(new DotEaten(tile.Column, tile.Row));
            PacMan.Pause(DotPauseTicks);
        }
        else
        {
            AddScore(EnergizerPoints);
            _events.Add(new EnergizerEaten(tile.Column, tile.Row));
            PacMan.Pause(EnergizerPauseTicks);
            Fright.Start(_levelData);
            ReverseGhosts();
            foreach (Ghost ghost in _ghosts)
            {
                if (Fright.IsActive)
                {
                    ghost.Frighten();
                }
                else
                {
                    ghost.EndFright();
                }
            }
        }

        HouseRelease.OnDotEaten();
        Fruits.OnDotsEaten(Maze.DotsEaten, _levelData);
    }

    private bool CheckCollisions()
    {
        TileCoord pacManTile = PacMan.Tile;
        foreach (Ghost ghost in _ghosts)
        {
            if (!ghost.CanCollideWithPacMan || ghost.Tile != pacManTile)
            {
                continue;
            }

            if (ghost.IsFrightened)
            {
                EatGhost(ghost);
            }
            else
            {
                _events.Add(s_pacManDied);
                EnterPhase(GamePhase.Dying);
            }

            return true;
        }

        return false;
    }

    private void EatGhost(Ghost ghost)
    {
        int points = Fright.NextGhostPoints();
        AddScore(points);
        _events.Add(new GhostEatenEvent(ghost.Id, points));
        ActivePopup = new ScorePopup(points, ghost.X, ghost.Y);
        _popupTicks = 0;
        ghost.BecomeEyes();
        ghost.IsVisible = false;
        PacMan.IsVisible = false;
        _eatenGhost = ghost;
        EnterPhase(GamePhase.GhostEaten);
    }

    private void TickGhostEaten()
    {
        // The eyes of ghosts eaten earlier keep heading home while the points are shown, as in the arcade.
        foreach (Ghost ghost in _ghosts)
        {
            if (!ReferenceEquals(ghost, _eatenGhost) && ghost.State is GhostState.Eyes or GhostState.Entering)
            {
                ghost.Update(Maze, SpeedFor(ghost), TargetFor(ghost), restrictUpTurns: false, _random);
            }
        }

        if (++_phaseTicks < GhostEatenTicks)
        {
            return;
        }

        PacMan.IsVisible = true;
        if (_eatenGhost is not null)
        {
            _eatenGhost.IsVisible = true;
            _eatenGhost = null;
        }

        ActivePopup = null;
        EnterPhase(GamePhase.Playing);
    }

    private void TickDying()
    {
        const int CollapseStart = DyingFreezeTicks + DyingAloneTicks;
        const int CollapseEnd = CollapseStart + DeathAnimationTicks;

        _phaseTicks++;
        if (_phaseTicks == DyingFreezeTicks)
        {
            SetGhostsVisible(false);
            Fruits.Clear();
            ActivePopup = null;
        }

        if (_phaseTicks > CollapseStart)
        {
            PacMan.DeathProgress = Math.Min(1, (_phaseTicks - CollapseStart) / (double)DeathAnimationTicks);
        }

        if (_phaseTicks == CollapseEnd + 1)
        {
            // The burst is gone and the screen is held empty for a moment before the next life.
            PacMan.IsVisible = false;
        }

        if (_phaseTicks < CollapseEnd + DeathHoldTicks)
        {
            return;
        }

        if (LivesInReserve == 0)
        {
            PacMan.IsVisible = false;
            _events.Add(s_gameOver);
            EnterPhase(GamePhase.GameOver);
            return;
        }

        LivesInReserve--;
        HouseRelease.OnLifeLost();
        _elroySuspended = true;
        ResetActors();
        EnterReady(ReadyTicks);
    }

    private void EnterLevelComplete()
    {
        _events.Add(new LevelCompleted(Level));
        Fright.Stop();
        foreach (Ghost ghost in _ghosts)
        {
            ghost.EndFright();
        }

        Fruits.Clear();
        EnterPhase(GamePhase.LevelComplete);
    }

    private void TickLevelComplete()
    {
        _phaseTicks++;
        if (_phaseTicks == LevelCompleteFreezeTicks)
        {
            SetGhostsVisible(false);
            ActivePopup = null;
        }

        if (_phaseTicks > LevelCompleteFreezeTicks)
        {
            MazeFlashOn = (_phaseTicks - LevelCompleteFreezeTicks - 1) / MazeFlashToggleTicks % 2 == 0;
        }

        if (_phaseTicks < LevelCompleteFreezeTicks + MazeFlashTicks)
        {
            return;
        }

        StartLevel(Level + 1);
        ResetActors();
        EnterReady(ReadyTicks);
    }

    private void StartLevel(int level)
    {
        Level = level;
        _levelData = LevelTable.Get(level);
        Maze.RestoreDots();
        HouseRelease.StartLevel(_levelData);
        _elroySuspended = false;

        _levelFruits.Clear();
        for (int l = Math.Max(1, level - MaxLevelFruits + 1); l <= level; l++)
        {
            _levelFruits.Add(LevelTable.FruitForLevel(l));
        }

        if (_inTick)
        {
            _events.Add(new LevelStarted(level));
        }
        else
        {
            _levelStartedPending = true;
        }
    }

    private void ResetActors()
    {
        PacMan.Reset();
        foreach (Ghost ghost in _ghosts)
        {
            ghost.Reset();
        }

        Modes.Reset(_levelData);
        Fright.Stop();
        Fruits.Clear();
        ActivePopup = null;
        _popupTicks = 0;
        _eatenGhost = null;
        MazeFlashOn = false;
    }

    private void ReverseGhosts()
    {
        foreach (Ghost ghost in _ghosts)
        {
            ghost.Reverse();
        }
    }

    private void AddScore(int points)
    {
        Score += points;
        if (Score > HighScore)
        {
            HighScore = Score;
        }

        if (!_extraLifeAwarded && Score >= ExtraLifeScore)
        {
            _extraLifeAwarded = true;
            LivesInReserve++;
            _events.Add(s_extraLifeAwarded);
        }
    }

    private void EnterReady(int ticks)
    {
        _readyTicks = ticks;
        SetActorsVisible(true);
        EnterPhase(GamePhase.Ready);
    }

    private void EnterPhase(GamePhase phase)
    {
        Phase = phase;
        _phaseTicks = 0;
    }

    private void SetActorsVisible(bool visible)
    {
        PacMan.IsVisible = visible;
        SetGhostsVisible(visible);
    }

    private void SetGhostsVisible(bool visible)
    {
        foreach (Ghost ghost in _ghosts)
        {
            ghost.IsVisible = visible;
        }
    }
}
