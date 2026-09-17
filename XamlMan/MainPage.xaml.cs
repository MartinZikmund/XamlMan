using XamlMan.Controls;

namespace XamlMan;

/// <summary>Temporary sprite gallery used to review the XAML visuals.</summary>
public sealed partial class MainPage : Page
{
    private static readonly string[] ClassicLayout =
    [
        "############################",
        "#............##............#",
        "#.####.#####.##.#####.####.#",
        "#o####.#####.##.#####.####o#",
        "#.####.#####.##.#####.####.#",
        "#..........................#",
        "#.####.##.########.##.####.#",
        "#.####.##.########.##.####.#",
        "#......##....##....##......#",
        "######.##### ## #####.######",
        "     #.##### ## #####.#     ",
        "     #.##          ##.#     ",
        "     #.## ###--### ##.#     ",
        "######.## #      # ##.######",
        "      .   #      #   .      ",
        "######.## #      # ##.######",
        "     #.## ######## ##.#     ",
        "     #.##          ##.#     ",
        "     #.## ######## ##.#     ",
        "######.## ######## ##.######",
        "#............##............#",
        "#.####.#####.##.#####.####.#",
        "#.####.#####.##.#####.####.#",
        "#o..##.......  .......##..o#",
        "###.##.##.########.##.##.###",
        "###.##.##.########.##.##.###",
        "#......##....##....##......#",
        "#.##########.##.##########.#",
        "#.##########.##.##########.#",
        "#..........................#",
        "############################",
    ];

    private static readonly SpriteDirection[] Directions =
        [SpriteDirection.Left, SpriteDirection.Right, SpriteDirection.Up, SpriteDirection.Down];

    private readonly List<PacManSprite> _chompers = new();
    private readonly List<PacManSprite> _dyingSprites = new();
    private readonly GhostSprite _toggledGhost = new() { Look = GhostSpriteLook.Frightened };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly DateTime _start = DateTime.UtcNow;

    public MainPage()
    {
        InitializeComponent();

        Maze.Layout = ClassicLayout;
        FlashingMaze.Layout = ClassicLayout;
        for (int column = 6; column <= 12; column++)
        {
            Maze.SetDotVisible(column, 23, false);
        }

        BuildPacManRows();
        BuildDeathRow();
        BuildGhostRows();
        BuildFruitRow();

        _timer.Tick += (_, _) => Animate();
        Loaded += (_, _) =>
        {
            ApplySectionFilter();
            _timer.Start();
        };
        Unloaded += (_, _) => _timer.Stop();
    }

    private void BuildPacManRows()
    {
        double[] openings = [0, 0.25, 0.5, 0.75, 1];
        foreach (SpriteDirection direction in Directions)
        {
            StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
            foreach (double opening in openings)
            {
                row.Children.Add(new PacManSprite { Facing = direction, MouthOpening = opening });
            }

            PacManSprite chomper = new() { Facing = direction };
            _chompers.Add(chomper);
            row.Children.Add(chomper);
            PacManRows.Children.Add(row);
        }
    }

    private void BuildDeathRow()
    {
        for (int i = 0; i <= 10; i++)
        {
            DeathRow.Children.Add(new PacManSprite { DeathProgress = i / 10.0 });
        }

        PacManSprite dying = new();
        _dyingSprites.Add(dying);
        DeathRow.Children.Add(dying);
    }

    private void BuildGhostRows()
    {
        foreach (string brushKey in new[] { "BlinkyBrush", "PinkyBrush", "InkyBrush", "ClydeBrush" })
        {
            StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
            Brush brush = (Brush)Application.Current.Resources[brushKey];
            foreach (SpriteDirection direction in Directions)
            {
                row.Children.Add(new GhostSprite { BodyBrush = brush, Facing = direction });
            }

            row.Children.Add(new GhostSprite { BodyBrush = brush, IsAnimating = false });
            GhostRows.Children.Add(row);
        }

        StackPanel looks = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
        looks.Children.Add(new GhostSprite { Look = GhostSpriteLook.Frightened });
        looks.Children.Add(new GhostSprite { Look = GhostSpriteLook.Frightened, IsAnimating = false });
        looks.Children.Add(new GhostSprite { Look = GhostSpriteLook.FrightenedFlash });

        // Pause paths: toggled from the timer, and paused as soon as it loads.
        looks.Children.Add(_toggledGhost);
        GhostSprite pausedOnLoad = new() { Look = GhostSpriteLook.FrightenedFlash };
        pausedOnLoad.Loaded += (_, _) => pausedOnLoad.IsAnimating = false;
        looks.Children.Add(pausedOnLoad);

        foreach (SpriteDirection direction in Directions)
        {
            looks.Children.Add(new GhostSprite { Look = GhostSpriteLook.Eyes, Facing = direction });
        }

        GhostRows.Children.Add(looks);
    }

    private void BuildFruitRow()
    {
        foreach (FruitSpriteKind kind in Enum.GetValues<FruitSpriteKind>())
        {
            FruitRow.Children.Add(new FruitSprite { Kind = kind });
        }
    }

    private void Animate()
    {
        double seconds = (DateTime.UtcNow - _start).TotalSeconds;

        // Chomp cycle of 4 frames at ~0.05 s each: closed, half, open, half.
        int frame = (int)(seconds / 0.05) % 4;
        double mouth = frame switch { 0 => 0, 2 => 1, _ => 0.5 };
        foreach (PacManSprite chomper in _chompers)
        {
            chomper.MouthOpening = mouth;
        }

        _toggledGhost.IsAnimating = (int)(seconds / 0.7) % 2 == 0;

        // 1.5 s death animation followed by a 0.5 s pause.
        double deathPhase = seconds % 2.0;
        foreach (PacManSprite dying in _dyingSprites)
        {
            dying.DeathProgress = Math.Min(deathPhase / 1.5, 1);
        }
    }

    /// <summary>Shows a single section enlarged when XAMLMAN_GALLERY_SECTION names one (for visual review).</summary>
    private void ApplySectionFilter()
    {
        string? section = Environment.GetEnvironmentVariable("XAMLMAN_GALLERY_SECTION");
        if (string.IsNullOrWhiteSpace(section) || FindName(section) is not FrameworkElement element)
        {
            return;
        }

        if (element.Parent is Panel panel)
        {
            panel.Children.Remove(element);
        }

        GalleryViewbox.Child = element;
    }
}
