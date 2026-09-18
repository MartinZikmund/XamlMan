using XamlMan.Core;
using XamlMan.Services;
using XamlMan.Views;

namespace XamlMan.Gameplay;

/// <summary>
/// Owns the engine, the frame loop and the renderer, and turns player commands (steer, start, pause) into engine calls.
/// </summary>
public sealed class GameSession
{
    // "GAME OVER" stays on the maze for a while before the title screen returns.
    private const int GameOverTitleDelayTicks = 3 * Game.TicksPerSecond;

    // The arcade shows "PLAYER ONE" with no actors for the first part of a new game's Ready.
    private const int PlayerOneIntroTicks = 2 * Game.TicksPerSecond;

    private readonly Game _game;
    private readonly GameLoop _loop;
    private readonly GameRenderer _renderer;
    private readonly HighScoreStore _highScoreStore;
    private int _savedHighScore;
    private long _gameOverTick = -1;
    private long _introEndTick = -1;
    private bool _canPause;

    public GameSession(GameBoard board, HighScoreStore highScoreStore)
    {
        _highScoreStore = highScoreStore;
        _savedHighScore = highScoreStore.Load();
        _game = new Game(highScore: _savedHighScore);
        _renderer = new GameRenderer(board);
        _loop = new GameLoop(OnTick, OnRender);
    }

    public bool IsPaused => _loop.IsPaused;

    /// <summary>True while the attract screen covers the maze (before the first game and after a game over).</summary>
    public bool IsTitleVisible => _game.Phase == GamePhase.Attract
        || (_game.Phase == GamePhase.GameOver && _game.TickCount - _gameOverTick >= GameOverTitleDelayTicks);

    /// <summary>True while a new game shows "PLAYER ONE" and the actors are still off the maze.</summary>
    public bool IsIntroVisible => _game.Phase == GamePhase.Ready && _game.TickCount < _introEndTick;

    public bool CanStart => _game.Phase is GamePhase.Attract or GamePhase.GameOver;

    public bool IsGameInProgress => !CanStart;

    /// <summary>True while a game is in progress and running, so Back or a HUD tap should pause it.</summary>
    public bool CanPause => IsGameInProgress && !IsPaused;

    /// <summary>Raised when <see cref="CanPause"/> changes; checked once per frame.</summary>
    public event EventHandler? CanPauseChanged;

    public void Start() => _loop.Start();

    public void Stop()
    {
        _loop.Stop();
        SaveHighScore();
    }

    public void Steer(Direction direction)
    {
        if (!IsPaused && IsGameInProgress)
        {
            _game.SetDesiredDirection(direction);
        }
    }

    public void StartNewGame()
    {
        _game.SetDesiredDirection(Direction.None);
        _game.StartNewGame();
        _gameOverTick = -1;
        _introEndTick = _game.TickCount + PlayerOneIntroTicks;
        _renderer.SyncMaze(_game.Maze);
        _loop.IsPaused = false;
    }

    /// <summary>Enter, Space or a tap: starts a game from the title / game over, or resumes a paused game.</summary>
    public void StartOrResume()
    {
        if (CanStart)
        {
            StartNewGame();
        }
        else if (IsPaused)
        {
            Resume();
        }
    }

    public void TogglePause()
    {
        if (IsPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (IsGameInProgress && !IsPaused)
        {
            _loop.IsPaused = true;
        }

        SaveHighScore();
    }

    public void Resume() => _loop.IsPaused = false;

    /// <summary>Persists the high score if it went up since the last save.</summary>
    public void SaveHighScore()
    {
        int highScore = _game.HighScore;
        if (highScore > _savedHighScore)
        {
            _savedHighScore = highScore;
            _highScoreStore.Save(highScore);
        }
    }

    private void OnTick()
    {
        _game.Tick();
        IReadOnlyList<GameEvent> events = _game.Events;
        if (events.Count == 0)
        {
            return;
        }

        _renderer.ApplyEvents(events);
        for (int i = 0; i < events.Count; i++)
        {
            if (events[i] is GameOverEvent)
            {
                _gameOverTick = _game.TickCount;
                SaveHighScore();
            }
        }
    }

    private void OnRender()
    {
        _renderer.Render(_game, IsPaused, IsTitleVisible, IsIntroVisible);

        bool canPause = CanPause;
        if (canPause != _canPause)
        {
            _canPause = canPause;
            CanPauseChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
