using System.Globalization;
using XamlMan.Controls;
using XamlMan.Core;
using XamlMan.Views;

namespace XamlMan.Gameplay;

/// <summary>
/// Maps engine state onto the <see cref="GameBoard"/> controls. Every value is cached so a frame only touches the
/// properties that changed, and the frame path does not allocate.
/// </summary>
public sealed class GameRenderer
{
    private const double SpriteHalfSize = 8;
    private const double ChompFramePixels = 2;
    private const int ChompFrames = 4;
    private const int OneUpBlinkTicks = 16;
    private const int PromptBlinkTicks = 24;
    private const int PacManAboveGhostsZIndex = 1;

    private readonly GameBoard _board;
    private readonly GhostSprite[] _ghostViews;

    private int _score = -1;
    private int _highScore = -1;
    private bool? _oneUpVisible;
    private bool? _readyVisible;
    private bool? _gameOverVisible;
    private bool? _mazeFlashing;
    private bool? _energizersBlinking;
    private bool? _titleVisible;
    private bool? _promptVisible;
    private bool? _pauseVisible;
    private bool? _pauseButtonVisible;
    private bool? _playerOneVisible;
    private bool? _pacManAboveGhosts;

    private bool? _pacManVisible;
    private double _pacManX = double.NaN;
    private double _pacManY = double.NaN;
    private SpriteDirection? _pacManFacing;
    private double _pacManMouth = double.NaN;
    private double _pacManDeath = double.NaN;

    private readonly bool?[] _ghostVisible = new bool?[4];
    private readonly double[] _ghostX = [double.NaN, double.NaN, double.NaN, double.NaN];
    private readonly double[] _ghostY = [double.NaN, double.NaN, double.NaN, double.NaN];
    private readonly SpriteDirection?[] _ghostFacing = new SpriteDirection?[4];
    private readonly GhostSpriteLook?[] _ghostLook = new GhostSpriteLook?[4];
    private bool? _ghostsAnimating;

    private Fruit? _fruit;
    private bool _fruitRendered;
    private ScorePopup? _popup;
    private bool _popupRendered;

    private int _lives = -1;
    private int _levelFruitCount = -1;
    private int _levelFruitLevel = -1;

    public GameRenderer(GameBoard board)
    {
        _board = board;
        _ghostViews = board.GhostViews;
    }

    /// <summary>Makes every dot and energizer match the engine's maze.</summary>
    public void SyncMaze(Maze maze)
    {
        MazeView view = _board.MazeLayer;
        for (int row = 0; row < Maze.Rows; row++)
        {
            for (int column = 0; column < Maze.Columns; column++)
            {
                TileKind tile = maze.GetTile(column, row);
                view.SetDotVisible(column, row, tile is TileKind.Dot or TileKind.Energizer);
            }
        }
    }

    /// <summary>Applies the maze changes raised by the last tick.</summary>
    public void ApplyEvents(IReadOnlyList<GameEvent> events)
    {
        for (int i = 0; i < events.Count; i++)
        {
            switch (events[i])
            {
                case DotEaten dot:
                    _board.MazeLayer.SetDotVisible(dot.Column, dot.Row, false);
                    break;
                case EnergizerEaten energizer:
                    _board.MazeLayer.SetDotVisible(energizer.Column, energizer.Row, false);
                    break;
                case LevelStarted:
                    _board.MazeLayer.ResetDots();
                    break;
            }
        }
    }

    /// <summary><paramref name="isIntroVisible"/> is the arcade's "PLAYER ONE" moment: no actors yet.</summary>
    public void Render(Game game, bool isPaused, bool isTitleVisible, bool isIntroVisible)
    {
        if (GameBoard.NeedsWholeScreenRepaint)
        {
            _board.RepaintWholeScreen();
        }

        GamePhase phase = game.Phase;
        bool isPlaying = phase == GamePhase.Playing && !isPaused;

        // Ghost skirts keep moving through the first second of the death, as in the arcade.
        bool ghostsAnimating = isPlaying || (phase == GamePhase.Dying && !isPaused && game.Ghosts[0].IsVisible);

        RenderHud(game, phase, isPaused);
        RenderMaze(game, isPlaying);
        RenderPacMan(game.PacMan, phase, isIntroVisible);
        RenderGhosts(game.Ghosts, ghostsAnimating, isIntroVisible);
        RenderFruit(game.ActiveFruit);
        RenderPopup(game.ActivePopup, phase);
        RenderBottomRow(game, isIntroVisible);

        SetVisible(_board.ReadyText, game.IsReadyTextVisible, ref _readyVisible);
        SetVisible(_board.GameOverText, game.IsGameOverTextVisible, ref _gameOverVisible);
        SetVisible(_board.PlayerOneText, isIntroVisible, ref _playerOneVisible);
        SetVisible(_board.PauseOverlay, isPaused, ref _pauseVisible);

        if (_titleVisible != isTitleVisible)
        {
            _titleVisible = isTitleVisible;
            _board.Title.Visibility = isTitleVisible ? Visibility.Visible : Visibility.Collapsed;
            _board.Title.SetAnimating(isTitleVisible);
        }

        if (isTitleVisible)
        {
            SetOpacity(_board.Title.PromptText, isPaused || game.TickCount / PromptBlinkTicks % 2 == 0, ref _promptVisible);
        }
    }

    private void RenderHud(Game game, GamePhase phase, bool isPaused)
    {
        int score = game.Score;
        if (score != _score)
        {
            _score = score;
            _board.ScoreText.Text = score == 0 ? "00" : score.ToString(CultureInfo.InvariantCulture);
        }

        int highScore = game.HighScore;
        if (highScore != _highScore)
        {
            _highScore = highScore;
            _board.HighScoreText.Text = highScore == 0 ? string.Empty : highScore.ToString(CultureInfo.InvariantCulture);
        }

        bool inGame = phase is not (GamePhase.Attract or GamePhase.GameOver);
        bool oneUpVisible = !inGame || isPaused || game.TickCount / OneUpBlinkTicks % 2 == 0;
        SetOpacity(_board.OneUpLabel, oneUpVisible, ref _oneUpVisible);
        SetVisible(_board.PauseButton, _board.HasTouchControls && inGame && !isPaused, ref _pauseButtonVisible);
    }

    private void RenderMaze(Game game, bool isPlaying)
    {
        bool flashing = game.MazeFlashOn;
        if (_mazeFlashing != flashing)
        {
            _mazeFlashing = flashing;
            _board.MazeLayer.IsFlashing = flashing;
        }

        if (_energizersBlinking != isPlaying)
        {
            _energizersBlinking = isPlaying;
            _board.MazeLayer.AreEnergizersBlinking = isPlaying;
        }
    }

    private void RenderPacMan(PacMan pacMan, GamePhase phase, bool isIntroVisible)
    {
        PacManSprite view = _board.PacManView;
        bool visible = pacMan.IsVisible && !isIntroVisible;
        SetVisible(view, visible, ref _pacManVisible);
        if (!visible)
        {
            return;
        }

        SetPosition(view, pacMan.X, pacMan.Y, ref _pacManX, ref _pacManY);

        if (pacMan.Facing != Direction.None)
        {
            SpriteDirection facing = ToSpriteDirection(pacMan.Facing);
            if (_pacManFacing != facing)
            {
                _pacManFacing = facing;
                view.Facing = facing;
            }
        }

        // A closed disc while waiting to start and during the level-complete flash, as in the arcade.
        double mouth = phase is GamePhase.Ready or GamePhase.LevelComplete ? 0 : ChompOpening(pacMan.DistanceTravelled);
        if (mouth != _pacManMouth)
        {
            _pacManMouth = mouth;
            view.MouthOpening = mouth;
        }

        double death = pacMan.DeathProgress;
        if (death != _pacManDeath)
        {
            _pacManDeath = death;
            view.DeathProgress = death;
        }
    }

    private void RenderGhosts(IReadOnlyList<Ghost> ghosts, bool isAnimating, bool isIntroVisible)
    {
        if (_ghostsAnimating != isAnimating)
        {
            _ghostsAnimating = isAnimating;
            foreach (GhostSprite view in _ghostViews)
            {
                view.IsAnimating = isAnimating;
            }
        }

        bool anyFrightened = false;
        for (int i = 0; i < ghosts.Count && i < _ghostViews.Length; i++)
        {
            Ghost ghost = ghosts[i];
            GhostSprite view = _ghostViews[i];
            anyFrightened |= ghost.Look is GhostLook.Frightened or GhostLook.FrightenedFlash;
            bool visible = ghost.IsVisible && !isIntroVisible;
            SetVisible(view, visible, ref _ghostVisible[i]);
            if (!visible)
            {
                continue;
            }

            SetPosition(view, ghost.X, ghost.Y, ref _ghostX[i], ref _ghostY[i]);

            if (ghost.Facing != Direction.None)
            {
                SpriteDirection facing = ToSpriteDirection(ghost.Facing);
                if (_ghostFacing[i] != facing)
                {
                    _ghostFacing[i] = facing;
                    view.Facing = facing;
                }
            }

            GhostSpriteLook look = ghost.Look switch
            {
                GhostLook.Frightened => GhostSpriteLook.Frightened,
                GhostLook.FrightenedFlash => GhostSpriteLook.FrightenedFlash,
                GhostLook.Eyes => GhostSpriteLook.Eyes,
                _ => GhostSpriteLook.Normal,
            };
            if (_ghostLook[i] != look)
            {
                _ghostLook[i] = look;
                view.Look = look;
            }
        }

        // Pac-Man slides over the frightened ghosts he is about to eat, and under them otherwise.
        if (_pacManAboveGhosts != anyFrightened)
        {
            _pacManAboveGhosts = anyFrightened;
            Canvas.SetZIndex(_board.PacManView, anyFrightened ? PacManAboveGhostsZIndex : 0);
        }
    }

    private void RenderFruit(Fruit? fruit)
    {
        if (_fruitRendered && ReferenceEquals(fruit, _fruit))
        {
            return;
        }

        _fruitRendered = true;
        _fruit = fruit;
        FruitSprite view = _board.FruitView;
        if (fruit is null)
        {
            view.Visibility = Visibility.Collapsed;
            return;
        }

        view.Kind = ToSpriteKind(fruit.Kind);
        Canvas.SetLeft(view, fruit.X - SpriteHalfSize);
        Canvas.SetTop(view, fruit.Y - SpriteHalfSize);
        view.Visibility = Visibility.Visible;
    }

    private void RenderPopup(ScorePopup? popup, GamePhase phase)
    {
        if (_popupRendered && ReferenceEquals(popup, _popup))
        {
            return;
        }

        _popupRendered = true;
        _popup = popup;
        ScorePopupSprite view = _board.PopupView;
        if (popup is null)
        {
            view.Visibility = Visibility.Collapsed;
            return;
        }

        // Ghost points only ever appear during the GhostEaten freeze; every other popup is a fruit's.
        view.IsFruitScore = phase != GamePhase.GhostEaten;
        view.Points = popup.Points;
        Canvas.SetLeft(view, popup.X - SpriteHalfSize);
        Canvas.SetTop(view, popup.Y - SpriteHalfSize);
        view.Visibility = Visibility.Visible;
    }

    private void RenderBottomRow(Game game, bool isIntroVisible)
    {
        // The arcade shows the life that is about to be put in play until "PLAYER ONE" disappears.
        int lives = Math.Min(game.LivesInReserve + (isIntroVisible ? 1 : 0), GameBoard.MaxLifeIcons);
        if (lives != _lives)
        {
            _lives = lives;
            PacManSprite[] icons = _board.LifeIcons;
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].Visibility = i < lives ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        IReadOnlyList<FruitKind> levelFruits = game.LevelFruits;
        int count = Math.Min(levelFruits.Count, GameBoard.MaxLevelFruitIcons);
        if (count == _levelFruitCount && game.Level == _levelFruitLevel)
        {
            return;
        }

        _levelFruitCount = count;
        _levelFruitLevel = game.Level;
        FruitSprite[] fruitIcons = _board.LevelFruitIcons;
        int first = levelFruits.Count - count;
        for (int i = 0; i < fruitIcons.Length; i++)
        {
            FruitSprite icon = fruitIcons[i];
            if (i < count)
            {
                icon.Kind = ToSpriteKind(levelFruits[first + i]);
                Canvas.SetLeft(icon, GameBoard.LevelFruitLeft(i));
                icon.Visibility = Visibility.Visible;
            }
            else
            {
                icon.Visibility = Visibility.Collapsed;
            }
        }
    }

    /// <summary>
    /// The arcade chomp cycle over the distance travelled: closed, half open, open, half open, each frame lasting
    /// <see cref="ChompFramePixels"/> px, so the closed disc and the open mouth get a full beat each.
    /// </summary>
    internal static double ChompOpening(double distance)
    {
        int frame = (int)(distance / ChompFramePixels) % ChompFrames;
        return frame switch
        {
            0 => 0,
            2 => 1,
            _ => 0.5,
        };
    }

    private static void SetPosition(UIElement view, double x, double y, ref double shownX, ref double shownY)
    {
        if (x != shownX)
        {
            shownX = x;
            Canvas.SetLeft(view, x - SpriteHalfSize);
        }

        if (y != shownY)
        {
            shownY = y;
            Canvas.SetTop(view, y - SpriteHalfSize);
        }
    }

    private static void SetVisible(UIElement element, bool visible, ref bool? shown)
    {
        if (shown != visible)
        {
            shown = visible;
            element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private static void SetOpacity(UIElement element, bool visible, ref bool? shown)
    {
        if (shown != visible)
        {
            shown = visible;
            element.Opacity = visible ? 1 : 0;
        }
    }

    private static SpriteDirection ToSpriteDirection(Direction direction) => direction switch
    {
        Direction.Up => SpriteDirection.Up,
        Direction.Down => SpriteDirection.Down,
        Direction.Right => SpriteDirection.Right,
        _ => SpriteDirection.Left,
    };

    private static FruitSpriteKind ToSpriteKind(FruitKind kind) => kind switch
    {
        FruitKind.Strawberry => FruitSpriteKind.Strawberry,
        FruitKind.Peach => FruitSpriteKind.Peach,
        FruitKind.Apple => FruitSpriteKind.Apple,
        FruitKind.Melon => FruitSpriteKind.Melon,
        FruitKind.Galaxian => FruitSpriteKind.Galaxian,
        FruitKind.Bell => FruitSpriteKind.Bell,
        FruitKind.Key => FruitSpriteKind.Key,
        _ => FruitSpriteKind.Cherry,
    };
}
