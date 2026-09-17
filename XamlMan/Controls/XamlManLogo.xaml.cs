using Microsoft.UI.Xaml.Media.Animation;

namespace XamlMan.Controls;

/// <summary>Arcade marquee title: extruded, outlined "XAML-MAN" lettering with a chomping Pac-Man.</summary>
public sealed partial class XamlManLogo : UserControl
{
    private const string Title = "XAML-MAN";
    private const double TitleFontSize = 20;

    // Extra space between letters so neighbouring outlines and extrusions keep a black gap.
    // Letters are laid out one by one because Uno Skia ignores CharacterSpacing.
    private const double LetterSpacing = 4.5;
    private const double OutlineWidth = 1.5;
    private static readonly double[] ExtrusionSteps = [3, 1.5];

    private readonly Storyboard _chompStoryboard;

    public XamlManLogo()
    {
        InitializeComponent();
        _chompStoryboard = (Storyboard)Resources["ChompStoryboard"];
        BuildTitle();

        Loaded += (_, _) => _chompStoryboard.Begin();
        Unloaded += (_, _) => _chompStoryboard.Stop();
    }

    private void BuildTitle()
    {
        ResourceDictionary resources = Application.Current.Resources;
        Brush shadowBrush = (Brush)resources["LogoShadowBrush"];
        Brush outlineBrush = (Brush)resources["LogoOutlineBrush"];
        Brush faceBrush = (Brush)resources["LogoFaceBrush"];

        TitleLayers.Spacing = LetterSpacing;
        foreach (char letter in Title)
        {
            // Back to front: extrusion rings, outline ring, face. Later letters draw over earlier extrusions.
            Grid layers = new();
            foreach (double step in ExtrusionSteps)
            {
                AddOutlineRing(layers, letter, shadowBrush, step);
            }

            AddOutlineRing(layers, letter, outlineBrush, 0);
            layers.Children.Add(CreateLetter(letter, faceBrush, 0, 0));
            TitleLayers.Children.Add(layers);
        }
    }

    private static void AddOutlineRing(Grid layers, char letter, Brush brush, double offset)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx != 0 || dy != 0)
                {
                    layers.Children.Add(CreateLetter(letter, brush, offset + (dx * OutlineWidth), offset + (dy * OutlineWidth)));
                }
            }
        }
    }

    private static TextBlock CreateLetter(char letter, Brush brush, double offsetX, double offsetY) => new()
    {
        Text = letter.ToString(),
        Style = (Style)Application.Current.Resources["ArcadeTextStyle"],
        FontSize = TitleFontSize,
        LineHeight = TitleFontSize,
        Foreground = brush,
        RenderTransform = new TranslateTransform { X = offsetX, Y = offsetY },
    };
}
