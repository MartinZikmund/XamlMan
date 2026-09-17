namespace XamlMan.Core;

public sealed record Fruit(FruitKind Kind, double X, double Y, int Points);

public sealed record ScorePopup(int Points, double X, double Y);

public abstract record GameEvent;

public sealed record DotEaten(int Column, int Row) : GameEvent;

public sealed record EnergizerEaten(int Column, int Row) : GameEvent;

public sealed record GhostEatenEvent(GhostId Ghost, int Points) : GameEvent;

public sealed record FruitEaten(FruitKind Kind, int Points) : GameEvent;

public sealed record ExtraLifeAwarded : GameEvent;

public sealed record PacManDied : GameEvent;

public sealed record LevelCompleted(int Level) : GameEvent;

/// <summary>A level has started and its dots have been restored.</summary>
public sealed record LevelStarted(int Level) : GameEvent;

public sealed record GameOverEvent : GameEvent;
