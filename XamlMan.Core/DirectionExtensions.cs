namespace XamlMan.Core;

public static class DirectionExtensions
{
    /// <summary>Directions in the arcade tie-break order.</summary>
    internal static readonly Direction[] TieBreakOrder = [Direction.Up, Direction.Left, Direction.Down, Direction.Right];

    public static Direction Opposite(this Direction direction) => direction switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => Direction.None,
    };

    public static int DeltaX(this Direction direction) => direction switch
    {
        Direction.Left => -1,
        Direction.Right => 1,
        _ => 0,
    };

    public static int DeltaY(this Direction direction) => direction switch
    {
        Direction.Up => -1,
        Direction.Down => 1,
        _ => 0,
    };

    public static bool IsHorizontal(this Direction direction) => direction is Direction.Left or Direction.Right;

    public static bool IsVertical(this Direction direction) => direction is Direction.Up or Direction.Down;

    public static bool IsPerpendicularTo(this Direction direction, Direction other) =>
        (direction.IsHorizontal() && other.IsVertical()) || (direction.IsVertical() && other.IsHorizontal());
}
