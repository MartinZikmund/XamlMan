namespace XamlMan.Core.Tests;

public class DirectionExtensionsTests
{
    [TestCase(Direction.Up, Direction.Down)]
    [TestCase(Direction.Down, Direction.Up)]
    [TestCase(Direction.Left, Direction.Right)]
    [TestCase(Direction.Right, Direction.Left)]
    [TestCase(Direction.None, Direction.None)]
    public void Opposite_ReturnsReverseDirection(Direction direction, Direction expected) =>
        Assert.That(direction.Opposite(), Is.EqualTo(expected));

    [TestCase(Direction.Up, 0, -1)]
    [TestCase(Direction.Down, 0, 1)]
    [TestCase(Direction.Left, -1, 0)]
    [TestCase(Direction.Right, 1, 0)]
    [TestCase(Direction.None, 0, 0)]
    public void Deltas_MatchScreenCoordinates(Direction direction, int dx, int dy)
    {
        Assert.That(direction.DeltaX(), Is.EqualTo(dx));
        Assert.That(direction.DeltaY(), Is.EqualTo(dy));
    }

    [Test]
    public void AxisHelpers_ClassifyDirections()
    {
        Assert.That(Direction.Left.IsHorizontal(), Is.True);
        Assert.That(Direction.Right.IsHorizontal(), Is.True);
        Assert.That(Direction.Up.IsVertical(), Is.True);
        Assert.That(Direction.Down.IsVertical(), Is.True);
        Assert.That(Direction.Up.IsHorizontal(), Is.False);
        Assert.That(Direction.None.IsHorizontal(), Is.False);
        Assert.That(Direction.None.IsVertical(), Is.False);
        Assert.That(Direction.Left.IsPerpendicularTo(Direction.Up), Is.True);
        Assert.That(Direction.Left.IsPerpendicularTo(Direction.Right), Is.False);
    }
}
