using System.Globalization;

namespace XamlMan.Controls;

/// <summary>A 16x16 score popup (ghost or fruit points) that fits within one sprite cell.</summary>
public sealed partial class ScorePopupSprite : UserControl
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(int),
        typeof(ScorePopupSprite),
        new PropertyMetadata(200, (d, _) => ((ScorePopupSprite)d).UpdateText()));

    public static readonly DependencyProperty IsFruitScoreProperty = DependencyProperty.Register(
        nameof(IsFruitScore),
        typeof(bool),
        typeof(ScorePopupSprite),
        new PropertyMetadata(false, (d, _) => ((ScorePopupSprite)d).UpdateStyle()));

    public ScorePopupSprite()
    {
        InitializeComponent();
        UpdateText();
    }

    public int Points
    {
        get => (int)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>True for fruit points (pink); false for ghost points (cyan).</summary>
    public bool IsFruitScore
    {
        get => (bool)GetValue(IsFruitScoreProperty);
        set => SetValue(IsFruitScoreProperty, value);
    }

    private void UpdateText() => PointsText.Text = Points.ToString(CultureInfo.InvariantCulture);

    private void UpdateStyle() =>
        PointsText.Style = (Style)Application.Current.Resources[IsFruitScore ? "FruitScorePopupTextStyle" : "ScorePopupTextStyle"];
}
