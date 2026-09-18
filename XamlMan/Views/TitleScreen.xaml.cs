using Microsoft.UI.Xaml.Media.Animation;
using XamlMan.Controls;

namespace XamlMan.Views;

/// <summary>Attract screen: logo, ghost roster revealed line by line, blinking point legend and the start prompt.</summary>
public sealed partial class TitleScreen : UserControl
{
    private readonly GhostSprite[] _ghosts;
    private readonly Storyboard _roster;
    private readonly Storyboard _energizer;
    private bool _isLoaded;
    private bool _isAnimating;

    public TitleScreen()
    {
        InitializeComponent();
        _ghosts = [BlinkyGhost, PinkyGhost, InkyGhost, ClydeGhost];
        _roster = (Storyboard)Resources["RosterStoryboard"];
        _energizer = (Storyboard)Resources["EnergizerStoryboard"];

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            UpdateStoryboards();
        };
        Unloaded += (_, _) =>
        {
            // A late Unloaded after a quick re-parent must not park a visible title.
            if (IsLoaded)
            {
                return;
            }

            _isLoaded = false;
            UpdateStoryboards();
        };
    }

    /// <summary>Runs or parks the attract animations (parked while the title is hidden).</summary>
    internal void SetAnimating(bool isAnimating)
    {
        foreach (GhostSprite ghost in _ghosts)
        {
            ghost.IsAnimating = isAnimating;
        }

        _isAnimating = isAnimating;
        UpdateStoryboards();
    }

    /// <summary>Names the touch gestures instead of the keyboard on devices that have no keyboard.</summary>
    internal void ShowTouchControls()
    {
        PromptText.Text = "TAP TO START";
        // "TAP THE SCORE" was wrong: the whole HUD row pauses, and the pause glyph GameBoard shows sits far from the score.
        ControlsHintText.Text = "SWIPE TO STEER    TAP TO PAUSE";
    }

    private void UpdateStoryboards()
    {
        if (_isAnimating && _isLoaded)
        {
            _roster.Begin();
            _energizer.Begin();
        }
        else
        {
            _roster.Stop();
            _energizer.Stop();
        }
    }
}
