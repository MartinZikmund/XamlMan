using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace XamlMan.Controls;

/// <summary>
/// Renders a maze layout (see docs/game-spec.md, section 3) as arcade-style wall outlines, dots and energizers.
/// </summary>
public sealed partial class MazeView : UserControl
{
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout),
        typeof(IReadOnlyList<string>),
        typeof(MazeView),
        new PropertyMetadata(null, (d, _) => ((MazeView)d).Rebuild()));

    public static readonly DependencyProperty IsFlashingProperty = DependencyProperty.Register(
        nameof(IsFlashing),
        typeof(bool),
        typeof(MazeView),
        new PropertyMetadata(false, (d, _) => ((MazeView)d).UpdateStates(true)));

    public static readonly DependencyProperty AreEnergizersBlinkingProperty = DependencyProperty.Register(
        nameof(AreEnergizersBlinking),
        typeof(bool),
        typeof(MazeView),
        new PropertyMetadata(false, (d, _) => ((MazeView)d).UpdateStates(true)));

    private const double DotSize = 2;
    private const double EnergizerSize = 8;

    private readonly Dictionary<(int Column, int Row), UIElement> _food = new();
    private bool _isLoaded;

    public MazeView()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            UpdateStates(false);
        };

        // Visual state storyboards keep running after unload on Uno, so park the Forever blink.
        Unloaded += (_, _) =>
        {
            if (IsLoaded)
            {
                return;
            }

            _isLoaded = false;
            UpdateStates(false);
        };
    }

    public IReadOnlyList<string>? Layout
    {
        get => (IReadOnlyList<string>?)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    public bool IsFlashing
    {
        get => (bool)GetValue(IsFlashingProperty);
        set => SetValue(IsFlashingProperty, value);
    }

    public bool AreEnergizersBlinking
    {
        get => (bool)GetValue(AreEnergizersBlinkingProperty);
        set => SetValue(AreEnergizersBlinkingProperty, value);
    }

    /// <summary>Makes every dot and energizer from <see cref="Layout"/> visible again.</summary>
    public void ResetDots()
    {
        foreach (UIElement element in _food.Values)
        {
            SetShown(element, true);
        }
    }

    /// <summary>Shows or hides the dot or energizer at the given tile. Tiles without food are ignored.</summary>
    public void SetDotVisible(int column, int row, bool visible)
    {
        if (_food.TryGetValue((column, row), out UIElement? element))
        {
            SetShown(element, visible);
        }
    }

    // Eaten food is hidden with Opacity: toggling Visibility inside the 240-dot layer stalls Uno Skia frames for
    // ~0.5 s (paint damage tracking), while Opacity stays cheap. Unchanged values are skipped.
    private static void SetShown(UIElement element, bool shown)
    {
        double opacity = shown ? 1 : 0;
        if (element.Opacity != opacity)
        {
            element.Opacity = opacity;
        }
    }

    private void Rebuild()
    {
        _food.Clear();
        DotLayer.Children.Clear();
        EnergizerLayer.Children.Clear();
        DoorLayer.Children.Clear();
        WallPath.Data = null;

        IReadOnlyList<string>? layout = Layout;
        if (layout is null || layout.Count == 0)
        {
            return;
        }

        MazeGeometry maze = MazeGeometryBuilder.Build(layout);
        WallPath.Data = CreateWallGeometry(maze);

        Brush doorBrush = (Brush)Application.Current.Resources["GhostDoorBrush"];
        foreach (MazeRect bar in maze.DoorBars)
        {
            Rectangle door = new()
            {
                Width = bar.Width,
                Height = bar.Height,
                Fill = doorBrush,
            };
            Canvas.SetLeft(door, bar.X);
            Canvas.SetTop(door, bar.Y);
            DoorLayer.Children.Add(door);
        }

        Brush dotBrush = (Brush)Application.Current.Resources["DotBrush"];
        foreach (MazeTile tile in maze.Dots)
        {
            AddFood(DotLayer, tile, DotSize, dotBrush);
        }

        foreach (MazeTile tile in maze.Energizers)
        {
            AddFood(EnergizerLayer, tile, EnergizerSize, dotBrush);
        }
    }

    private void AddFood(Canvas layer, MazeTile tile, double size, Brush brush)
    {
        const double half = MazeGeometryBuilder.TileSize / 2.0;
        Ellipse food = new()
        {
            Width = size,
            Height = size,
            Fill = brush,
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(food, (tile.Column * MazeGeometryBuilder.TileSize) + half - (size / 2));
        Canvas.SetTop(food, (tile.Row * MazeGeometryBuilder.TileSize) + half - (size / 2));
        layer.Children.Add(food);
        _food[(tile.Column, tile.Row)] = food;
    }

    private static PathGeometry CreateWallGeometry(MazeGeometry maze)
    {
        PathGeometry geometry = new();
        foreach (MazePathFigure source in maze.ToFigures())
        {
            PathFigure figure = new()
            {
                StartPoint = ToPoint(source.Start),
                IsClosed = source.IsClosed,
                IsFilled = false,
            };

            foreach (MazePathSegment segment in source.Segments)
            {
                figure.Segments.Add(segment switch
                {
                    MazeArcSegment arc => new ArcSegment
                    {
                        Point = ToPoint(arc.To),
                        Size = new Size(arc.Radius, arc.Radius),
                        SweepDirection = arc.IsClockwise ? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
                    },
                    _ => new LineSegment { Point = ToPoint(segment.To) },
                });
            }

            geometry.Figures.Add(figure);
        }

        return geometry;
    }

    private static Point ToPoint(MazePoint point) => new(point.X, point.Y);

    private void UpdateStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsFlashing ? "WallsFlashing" : "WallsNormal", useTransitions);
        VisualStateManager.GoToState(this, AreEnergizersBlinking && _isLoaded ? "EnergizersBlinking" : "EnergizersSteady", useTransitions);
    }
}
