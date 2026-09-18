using Windows.Foundation;

namespace XamlMan.Controls;

/// <summary>A 16x16 Pac-Man drawn as a pie-shaped <see cref="PathGeometry"/>.</summary>
public sealed partial class PacManSprite : UserControl
{
    public static readonly DependencyProperty FacingProperty = DependencyProperty.Register(
        nameof(Facing),
        typeof(SpriteDirection),
        typeof(PacManSprite),
        new PropertyMetadata(SpriteDirection.Left, OnShapeChanged));

    public static readonly DependencyProperty MouthOpeningProperty = DependencyProperty.Register(
        nameof(MouthOpening),
        typeof(double),
        typeof(PacManSprite),
        new PropertyMetadata(0.0, OnShapeChanged));

    public static readonly DependencyProperty DeathProgressProperty = DependencyProperty.Register(
        nameof(DeathProgress),
        typeof(double),
        typeof(PacManSprite),
        new PropertyMetadata(0.0, OnShapeChanged));

    private const double Center = 8;
    private const double Radius = 6.5;

    // The arcade mouth: the corner sits 3 px behind the centre and the lips open up to 60 degrees each side.
    private const double MaxMouthHalfAngle = 60;
    private const double MouthCornerBehindCenter = 3;

    // Death: the mouth opens from facing up until the disc is gone, then a short burst of lines expands.
    private const double CollapseEnd = 0.85;
    private const double DeathStartHalfAngle = 30;
    private const int PopRayCount = 8;
    private const double PopStartRadius = 2;
    private const double PopEndRadius = 5.5;
    private const double PopRayLength = 2;

    private readonly PathFigure _bodyFigure;
    private readonly LineSegment _mouthEdge = new();
    private readonly ArcSegment[] _arcs = new ArcSegment[3];
    private readonly PathFigure[] _popRays = new PathFigure[PopRayCount];
    private readonly LineSegment[] _popRayEnds = new LineSegment[PopRayCount];

    private double _shownDirection = double.NaN;
    private double _shownHalfAngle = double.NaN;
    private double _shownCornerOffset = double.NaN;
    private double _shownPopRadius = double.NaN;

    public PacManSprite()
    {
        InitializeComponent();

        _bodyFigure = new PathFigure { StartPoint = new Point(Center, Center), IsClosed = true, IsFilled = true };
        _bodyFigure.Segments.Add(_mouthEdge);
        for (int i = 0; i < _arcs.Length; i++)
        {
            _arcs[i] = new ArcSegment { Size = new Size(Radius, Radius), SweepDirection = SweepDirection.Clockwise };
            _bodyFigure.Segments.Add(_arcs[i]);
        }

        PathGeometry body = new();
        body.Figures.Add(_bodyFigure);
        BodyPath.Data = body;

        PathGeometry pop = new();
        for (int i = 0; i < PopRayCount; i++)
        {
            _popRayEnds[i] = new LineSegment();
            _popRays[i] = new PathFigure { IsClosed = false, IsFilled = false };
            _popRays[i].Segments.Add(_popRayEnds[i]);
            pop.Figures.Add(_popRays[i]);
        }

        PopPath.Data = pop;
        UpdateShape();
    }

    public SpriteDirection Facing
    {
        get => (SpriteDirection)GetValue(FacingProperty);
        set => SetValue(FacingProperty, value);
    }

    /// <summary>0 = closed (full disc), 1 = fully open (lips 60 degrees each side of the facing direction).</summary>
    public double MouthOpening
    {
        get => (double)GetValue(MouthOpeningProperty);
        set => SetValue(MouthOpeningProperty, value);
    }

    /// <summary>0 = alive; 0..1 plays the death animation (collapse until ~0.85, then the pop).</summary>
    public double DeathProgress
    {
        get => (double)GetValue(DeathProgressProperty);
        set => SetValue(DeathProgressProperty, value);
    }

    private static void OnShapeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((PacManSprite)d).UpdateShape();

    private void UpdateShape()
    {
        double death = Math.Clamp(DeathProgress, 0, 1);
        if (double.IsNaN(death) || death <= 0)
        {
            ShowBody(DirectionAngle(Facing), Math.Clamp(MouthOpening, 0, 1) * MaxMouthHalfAngle, MouthCornerBehindCenter);
            HidePop();
        }
        else if (death < CollapseEnd)
        {
            double t = death / CollapseEnd;
            ShowBody(DirectionAngle(SpriteDirection.Up), DeathStartHalfAngle + ((180 - DeathStartHalfAngle) * t), 0);
            HidePop();
        }
        else
        {
            BodyPath.Visibility = Visibility.Collapsed;
            ShowPop((death - CollapseEnd) / (1 - CollapseEnd));
        }
    }

    /// <param name="cornerOffset">How far behind the centre (away from <paramref name="directionDegrees"/>) the mouth corner sits.</param>
    private void ShowBody(double directionDegrees, double halfAngleDegrees, double cornerOffset)
    {
        if (halfAngleDegrees >= 179.5)
        {
            BodyPath.Visibility = Visibility.Collapsed;
            return;
        }

        BodyPath.Visibility = Visibility.Visible;
        if (directionDegrees == _shownDirection && halfAngleDegrees == _shownHalfAngle && cornerOffset == _shownCornerOffset)
        {
            return;
        }

        _shownDirection = directionDegrees;
        _shownHalfAngle = halfAngleDegrees;
        _shownCornerOffset = cornerOffset;

        // Angles grow clockwise on screen (y points down); the body sweeps from the upper lip to the lower lip.
        double start = directionDegrees + halfAngleDegrees;
        double step = (360 - (2 * halfAngleDegrees)) / _arcs.Length;
        _bodyFigure.StartPoint = PointAt(directionDegrees + 180, cornerOffset);
        _mouthEdge.Point = PointAt(start, Radius);
        for (int i = 0; i < _arcs.Length; i++)
        {
            _arcs[i].Point = PointAt(start + (step * (i + 1)), Radius);
        }
    }

    private void ShowPop(double t)
    {
        PopPath.Visibility = Visibility.Visible;
        double inner = PopStartRadius + ((PopEndRadius - PopStartRadius) * Math.Clamp(t, 0, 1));
        if (inner == _shownPopRadius)
        {
            return;
        }

        _shownPopRadius = inner;
        for (int i = 0; i < PopRayCount; i++)
        {
            double angle = (360.0 / PopRayCount * i) + 22.5;
            _popRays[i].StartPoint = PointAt(angle, inner);
            _popRayEnds[i].Point = PointAt(angle, inner + PopRayLength);
        }
    }

    private void HidePop() => PopPath.Visibility = Visibility.Collapsed;

    private static double DirectionAngle(SpriteDirection direction) => direction switch
    {
        SpriteDirection.Right => 0,
        SpriteDirection.Down => 90,
        SpriteDirection.Left => 180,
        _ => 270,
    };

    private static Point PointAt(double degrees, double radius)
    {
        double radians = degrees * Math.PI / 180;
        return new Point(Center + (radius * Math.Cos(radians)), Center + (radius * Math.Sin(radians)));
    }
}
