using XamlMan.Controls;

namespace XamlMan.Views;

/// <summary>The arcade screen: HUD, maze, actors, messages, title and pause overlays on a 224x288 canvas.</summary>
public sealed partial class GameBoard : UserControl
{
    public const int MaxLifeIcons = 5;
    public const int MaxLevelFruitIcons = 7;

    private const double BottomRowLeft = 16;
    private const double BottomRowRight = 208;
    private const double IconSize = 16;

    public GameBoard()
    {
        InitializeComponent();
        MazeLayer.Layout = Core.Maze.ClassicLayout;
        GhostViews = [BlinkyView, PinkyView, InkyView, ClydeView];

        LifeIcons = new PacManSprite[MaxLifeIcons];
        for (int i = 0; i < MaxLifeIcons; i++)
        {
            PacManSprite life = new() { Facing = SpriteDirection.Left, MouthOpening = 0.6, Visibility = Visibility.Collapsed };
            Canvas.SetLeft(life, BottomRowLeft + (i * IconSize));
            LivesLayer.Children.Add(life);
            LifeIcons[i] = life;
        }

        LevelFruitIcons = new FruitSprite[MaxLevelFruitIcons];
        for (int i = 0; i < MaxLevelFruitIcons; i++)
        {
            FruitSprite fruit = new() { Visibility = Visibility.Collapsed };
            LevelFruitsLayer.Children.Add(fruit);
            LevelFruitIcons[i] = fruit;
        }

        if (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS())
        {
            // Mobile has no keyboard: the prompts name the touch gestures instead.
            HasTouchControls = true;
            Title.ShowTouchControls();
            PauseHintText.Text = "TAP TO RESUME";
        }
    }

    /// <summary>
    /// Uno's Skia desktop heads repaint only the damaged parts of a frame, and at fractional display scales that
    /// leaves 1-px seams wherever a moving sprite's repaint boundary cuts through a maze wall stroke. There the
    /// whole screen is repainted every frame instead (<see cref="RepaintWholeScreen"/>).
    /// </summary>
    internal static bool NeedsWholeScreenRepaint { get; } =
#if HAS_UNO
        !OperatingSystem.IsBrowser() && !OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS();
#else
        false;
#endif

    /// <summary>Damages the whole screen so this frame is repainted in full instead of partially.</summary>
    internal void RepaintWholeScreen() => RepaintSurfaceOffset.X = RepaintSurfaceOffset.X == 0 ? 0.01 : 0;

    /// <summary>True on phones and tablets, which show touch hints and the HUD pause button.</summary>
    internal bool HasTouchControls { get; }

    /// <summary>Ghost sprites ordered Blinky, Pinky, Inky, Clyde (the engine's order).</summary>
    internal GhostSprite[] GhostViews { get; }

    internal PacManSprite[] LifeIcons { get; }

    internal FruitSprite[] LevelFruitIcons { get; }

    /// <summary>
    /// Left edge of the level fruit icon at <paramref name="index"/> of the oldest-first level fruit list.
    /// Like the arcade, the oldest fruit keeps the rightmost slot and newer ones are added to its left.
    /// </summary>
    internal static double LevelFruitLeft(int index) => BottomRowRight - IconSize - (index * IconSize);
}
