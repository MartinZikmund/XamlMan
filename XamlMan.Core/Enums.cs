namespace XamlMan.Core;

public enum Direction
{
    None,
    Up,
    Left,
    Down,
    Right,
}

public enum TileKind
{
    Empty,
    Wall,
    Dot,
    Energizer,
    Door,
}

public enum GhostId
{
    Blinky,
    Pinky,
    Inky,
    Clyde,
}

public enum GhostLook
{
    Normal,
    Frightened,
    FrightenedFlash,
    Eyes,
}

public enum GamePhase
{
    Attract,
    Ready,
    Playing,
    GhostEaten,
    Dying,
    LevelComplete,
    GameOver,
}

public enum FruitKind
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
