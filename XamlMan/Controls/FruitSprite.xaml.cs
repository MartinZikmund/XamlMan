namespace XamlMan.Controls;

public enum FruitSpriteKind
{
    Cherry,
    Strawberry,
    Peach,
    Apple,
    Melon,
    Galaxian,
    Bell,
    Key,
}

/// <summary>A 16x16 bonus symbol; each <see cref="FruitSpriteKind"/> is a visual state.</summary>
public sealed partial class FruitSprite : UserControl
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind),
        typeof(FruitSpriteKind),
        typeof(FruitSprite),
        new PropertyMetadata(FruitSpriteKind.Cherry, (d, _) => ((FruitSprite)d).UpdateState()));

    public FruitSprite()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateState();
    }

    public FruitSpriteKind Kind
    {
        get => (FruitSpriteKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private void UpdateState() => VisualStateManager.GoToState(this, Kind.ToString(), false);
}
