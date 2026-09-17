using Microsoft.UI.Xaml.Media.Animation;

namespace XamlMan.Controls;

public enum GhostSpriteLook
{
    Normal,
    Frightened,
    FrightenedFlash,
    Eyes,
}

/// <summary>A 16x16 ghost with an animated skirt, eyes that follow <see cref="Facing"/> and frightened looks.</summary>
public sealed partial class GhostSprite : UserControl
{
    public static readonly DependencyProperty BodyBrushProperty = DependencyProperty.Register(
        nameof(BodyBrush),
        typeof(Brush),
        typeof(GhostSprite),
        new PropertyMetadata(null, (d, _) => ((GhostSprite)d).ApplyBodyBrush()));

    public static readonly DependencyProperty FacingProperty = DependencyProperty.Register(
        nameof(Facing),
        typeof(SpriteDirection),
        typeof(GhostSprite),
        new PropertyMetadata(SpriteDirection.Left, (d, _) => ((GhostSprite)d).UpdateStates()));

    public static readonly DependencyProperty LookProperty = DependencyProperty.Register(
        nameof(Look),
        typeof(GhostSpriteLook),
        typeof(GhostSprite),
        new PropertyMetadata(GhostSpriteLook.Normal, (d, _) => ((GhostSprite)d).UpdateStates()));

    public static readonly DependencyProperty IsAnimatingProperty = DependencyProperty.Register(
        nameof(IsAnimating),
        typeof(bool),
        typeof(GhostSprite),
        new PropertyMetadata(true, (d, _) => ((GhostSprite)d).UpdateSkirtAnimation()));

    private readonly Storyboard _skirtStoryboard;
    private bool _isLoaded;
    private bool _isSkirtStarted;

    public GhostSprite()
    {
        InitializeComponent();
        _skirtStoryboard = (Storyboard)Resources["SkirtStoryboard"];
        ApplyBodyBrush();

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            UpdateStates();
            UpdateSkirtAnimation();
        };
        Unloaded += (_, _) =>
        {
            // A late Unloaded after a quick re-parent must not stop a live ghost.
            if (IsLoaded)
            {
                return;
            }

            _isLoaded = false;
            _skirtStoryboard.Stop();
            _isSkirtStarted = false;
        };
    }

    /// <summary>Body color for the <see cref="GhostSpriteLook.Normal"/> look (e.g. BlinkyBrush).</summary>
    public Brush? BodyBrush
    {
        get => (Brush?)GetValue(BodyBrushProperty);
        set => SetValue(BodyBrushProperty, value);
    }

    public SpriteDirection Facing
    {
        get => (SpriteDirection)GetValue(FacingProperty);
        set => SetValue(FacingProperty, value);
    }

    public GhostSpriteLook Look
    {
        get => (GhostSpriteLook)GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    /// <summary>Whether the skirt animation runs; false pauses it on the current frame.</summary>
    public bool IsAnimating
    {
        get => (bool)GetValue(IsAnimatingProperty);
        set => SetValue(IsAnimatingProperty, value);
    }

    private void ApplyBodyBrush()
    {
        Brush brush = BodyBrush ?? (Brush)Application.Current.Resources["BlinkyBrush"];
        BodyFrameA.Fill = brush;
        BodyFrameB.Fill = brush;
    }

    private void UpdateStates()
    {
        string look = Look switch
        {
            GhostSpriteLook.Frightened => "Frightened",
            GhostSpriteLook.FrightenedFlash => "FrightenedFlash",
            GhostSpriteLook.Eyes => "Eyes",
            _ => "Normal",
        };

        string facing = Facing switch
        {
            SpriteDirection.Right => "LookRight",
            SpriteDirection.Up => "LookUp",
            SpriteDirection.Down => "LookDown",
            _ => "LookLeft",
        };

        VisualStateManager.GoToState(this, look, false);
        VisualStateManager.GoToState(this, facing, false);
    }

    private void UpdateSkirtAnimation()
    {
        if (!_isLoaded)
        {
            return;
        }

        if (IsAnimating == _isSkirtStarted)
        {
            return;
        }

        if (IsAnimating)
        {
            _skirtStoryboard.Begin();
            _isSkirtStarted = true;
        }
        else
        {
            // Storyboard.Pause throws on Uno when the queued start has not run yet; Stop is always safe,
            // so stop and keep the current frame as the local value.
            double frameOffset = SkirtFrameOffset.X;
            _skirtStoryboard.Stop();
            SkirtFrameOffset.X = frameOffset;
            _isSkirtStarted = false;
        }
    }
}
