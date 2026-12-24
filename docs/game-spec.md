# XAML-MAN Game Specification

XAML-MAN is a faithful clone of the 1980 arcade maze game, rendered entirely with XAML
primitives (`Path`, `Ellipse`, `Rectangle`, `TextBlock`, storyboards and visual states).
No bitmaps, no sprite sheets and no immediate-mode canvas drawing are used.

The behavior below follows the well-documented arcade mechanics (see *The Pac-Man Dossier*
by Jamey Pittman). Where the arcade behavior is intentionally simplified, the simplification is
called out explicitly.

## 1. Solution layout

| Project | Purpose |
| --- | --- |
| `XamlMan.Core` | Pure .NET (`net11.0`) game engine. No UI dependencies. Deterministic, fully unit tested. |
| `XamlMan.Core.Tests` | NUnit tests for the engine. |
| `XamlMan` | Uno Platform single-project app (Android, iOS, WebAssembly, Desktop, WinAppSDK). Renders the game with XAML. |

## 2. Coordinate system and timing

* The maze is **28 columns × 31 rows** of tiles. A tile is **8 × 8 logical pixels**, so the maze is
  **224 × 248** pixels.
* The full arcade screen is **28 × 36 tiles (224 × 288 px)**: 3 tile rows of HUD above the maze
  and 2 rows below it. The UI adds the 24 px offset; the engine only works in maze space.
* Tile `(col, row)` covers pixels `[col*8, col*8+8) × [row*8, row*8+8)`; its center is
  `(col*8 + 4, row*8 + 4)`.
* Actor positions are the **pixel center** of the actor, as `double`, in maze space.
  An actor's current tile is `(floor(x / 8), floor(y / 8))` (column wrapped into `0..27` in the tunnel).
* The engine runs at a fixed **60 ticks per second**. `Game.Tick()` advances exactly one tick.
  All durations below are given in seconds; convert with `ticks = round(seconds * 60)`.
* **100 % speed = 75.75757625 px/s = 1.262626 px/tick.**

## 3. Maze

```
############################
#............##............#
#.####.#####.##.#####.####.#
#o####.#####.##.#####.####o#
#.####.#####.##.#####.####.#
#..........................#
#.####.##.########.##.####.#
#.####.##.########.##.####.#
#......##....##....##......#
######.##### ## #####.######
     #.##### ## #####.#
     #.##          ##.#
     #.## ###--### ##.#
######.## #      # ##.######
      .   #      #   .
######.## #      # ##.######
     #.## ######## ##.#
     #.##          ##.#
     #.## ######## ##.#
######.## ######## ##.######
#............##............#
#.####.#####.##.#####.####.#
#.####.#####.##.#####.####.#
#o..##.......  .......##..o#
###.##.##.########.##.##.###
###.##.##.########.##.##.###
#......##....##....##......#
#.##########.##.##########.#
#.##########.##.##########.#
#..........................#
############################
```

Legend: `#` wall, `.` dot, `o` energizer, `-` ghost-house door, space = empty walkable tile.
Rows are right-padded with spaces to 28 characters. The layout must contain exactly
**240 dots and 4 energizers**. Tiles outside the maze boundary on rows other than the tunnel row
(for example the empty areas left/right of rows 9–19) are *not* reachable by any actor.

Named locations (tile coordinates, `x.5` = centered between two tiles):

| Name | Tile | Pixel center |
| --- | --- | --- |
| Pac-Man start | (13.5, 23) | (112, 188) |
| Blinky start / house exit point | (13.5, 11) | (112, 92) |
| Pinky start (house center) | (13.5, 14) | (112, 116) |
| Inky start | (11.5, 14) | (96, 116) |
| Clyde start | (15.5, 14) | (128, 116) |
| Fruit | (13.5, 17) | (112, 140) |
| Tunnel row | row 14 | columns 0–5 and 22–27 are "tunnel slow" tiles |
| No-up-turn tiles (scatter/chase only) | (12, 11), (15, 11), (12, 23), (15, 23) | |

Ghost house interior: rows 13–15, columns 11–16. Door: `(13, 12)` and `(14, 12)`.

**Tunnel wrap:** on row 14 an actor whose `x` leaves `[0, 224)` wraps around (`x += 224` or
`x -= 224`). The UI clips the maze so the wrap is invisible.

## 4. Game flow

`GamePhase` values:

| Phase | Behavior |
| --- | --- |
| `Attract` | Initial state before the first game. Nothing moves. `StartNewGame()` leaves it. |
| `Ready` | "READY!" is shown. Actors are visible but frozen. 3 s at the start of a new game, 2 s after a death or at the start of a level. Then `Playing`. |
| `Playing` | Normal gameplay. |
| `GhostEaten` | 1 s freeze after eating a ghost. Pac-Man and the eaten ghost are hidden; a score popup is shown at the ghost's position. Everything else is frozen. Then back to `Playing`. |
| `Dying` | 1 s freeze with everything visible, then ghosts and fruit hide and Pac-Man plays a 1.5 s death animation (`PacMan.DeathProgress` 0 → 1). Then either `Ready` (actors reset, dots kept) or `GameOver`. |
| `LevelComplete` | 1 s freeze, then the maze flashes white/blue for 2 s (`MazeFlashOn` toggles every 0.2 s). Then the next level starts (dots restored, actors reset) in `Ready`. |
| `GameOver` | "GAME OVER" is shown. Nothing moves. `StartNewGame()` starts over. |

* A game starts with **3 lives**: one in play and `LivesInReserve = 2`.
  Losing a life with `LivesInReserve == 0` ends the game.
* **Extra life** once, at 10,000 points.
* **Scoring:** dot 10, energizer 50, ghosts 200 / 400 / 800 / 1600 (sequence resets with each energizer), fruit per table below.
* `HighScore` is `max(HighScore, Score)`; the app supplies the persisted initial value.

## 5. Level tables

Speeds are percentages of 100 % speed (section 2).

| Level | Pac-Man | Pac-Man frightened | Ghost | Ghost frightened | Ghost tunnel | Fright time (s) | Flashes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 80 | 90 | 75 | 50 | 40 | 6 | 5 |
| 2 | 90 | 95 | 85 | 55 | 45 | 5 | 5 |
| 3 | 90 | 95 | 85 | 55 | 45 | 4 | 5 |
| 4 | 90 | 95 | 85 | 55 | 45 | 3 | 5 |
| 5 | 100 | 100 | 95 | 60 | 50 | 2 | 5 |
| 6 | 100 | 100 | 95 | 60 | 50 | 5 | 5 |
| 7 | 100 | 100 | 95 | 60 | 50 | 2 | 5 |
| 8 | 100 | 100 | 95 | 60 | 50 | 2 | 5 |
| 9 | 100 | 100 | 95 | 60 | 50 | 1 | 3 |
| 10 | 100 | 100 | 95 | 60 | 50 | 5 | 5 |
| 11 | 100 | 100 | 95 | 60 | 50 | 2 | 5 |
| 12 | 100 | 100 | 95 | 60 | 50 | 1 | 3 |
| 13 | 100 | 100 | 95 | 60 | 50 | 1 | 3 |
| 14 | 100 | 100 | 95 | 60 | 50 | 3 | 5 |
| 15 | 100 | 100 | 95 | 60 | 50 | 1 | 3 |
| 16 | 100 | 100 | 95 | 60 | 50 | 1 | 3 |
| 17 | 100 | 100 | 95 | 60 | 50 | 0 | 0 |
| 18 | 100 | 100 | 95 | 60 | 50 | 1 | 3 |
| 19–20 | 100 | 100 | 95 | 60 | 50 | 0 | 0 |
| 21+ | 90 | 90 | 95 | 60 | 50 | 0 | 0 |

* **Eaten ghost eyes** move at 150 % speed and ignore tunnel slowdown.
* **Dot pauses:** Pac-Man does not move for 1 tick after eating a dot and 3 ticks after eating an energizer
  (this replaces the arcade's separate "eating dots" speed column).
* **Fright time 0:** eating an energizer still scores and reverses ghosts but does not frighten them.
* **Flashing:** each flash lasts 0.4 s (0.2 s white, 0.2 s blue). Flashing starts when the remaining
  fright time is `≤ flashes × 0.4 s`.

**Cruise Elroy** (Blinky only, not while frightened): when dots remaining (dots + energizers) drop to the
threshold, Blinky's normal and tunnel-independent speed rises, and he keeps chasing Pac-Man during scatter
phases.

| Level | Elroy 1 dots / speed | Elroy 2 dots / speed |
| --- | --- | --- |
| 1 | 20 / 80 | 10 / 85 |
| 2 | 30 / 90 | 15 / 95 |
| 3–4 | 40 / 90 | 20 / 95 |
| 5 | 40 / 100 | 20 / 105 |
| 6–8 | 50 / 100 | 25 / 105 |
| 9–11 | 60 / 100 | 30 / 105 |
| 12–14 | 80 / 100 | 40 / 105 |
| 15–18 | 100 / 100 | 50 / 105 |
| 19+ | 120 / 100 | 60 / 105 |

After Pac-Man dies, Elroy is suspended until Clyde has left the house.

**Fruit:**

| Level | Fruit | Points |
| --- | --- | --- |
| 1 | Cherry | 100 |
| 2 | Strawberry | 300 |
| 3–4 | Peach | 500 |
| 5–6 | Apple | 700 |
| 7–8 | Melon | 1000 |
| 9–10 | Galaxian | 2000 |
| 11–12 | Bell | 3000 |
| 13+ | Key | 5000 |

A fruit appears at the fruit location after **70** and again after **170** dots/energizers have been eaten in the
level. It stays for a seeded-random 9–10 s or until eaten (Pac-Man's tile is `(13, 17)` or `(14, 17)`).
Eating it shows a points popup at the fruit location for 2 s. The HUD shows the fruits of the last 7 levels
(`LevelFruits`).

## 6. Pac-Man movement

* `SetDesiredDirection(dir)` stores the player's requested direction. It persists until replaced.
* **Reversing** (desired direction is opposite to the current one) is applied immediately.
* **Turning** into a perpendicular direction is allowed when the tile adjacent to Pac-Man's current tile in that
  direction is walkable and Pac-Man is within **4 px** of the current tile's center along the axis of travel
  (before or after the center). This is the arcade "cornering" behavior: after turning, Pac-Man moves in the
  new direction *and* moves toward the tile center on the old axis by the same step each tick until aligned,
  so he visibly cuts the corner.
* If the tile ahead is a wall, Pac-Man stops at the tile center (`IsMoving = false`) and keeps his facing.
* Pac-Man can never enter walls or the ghost-house door.
* Movement must never skip a tile center: when a step would cross a tile center, the step is split at the center
  so turning and stopping decisions are evaluated exactly at the center.
* At the start of every life Pac-Man faces left and is moving left.

## 7. Ghosts

### 7.1 Modes

* **Scatter / chase schedule** (the timer pauses while ghosts are frightened):

  | Levels | S | C | S | C | S | C | S | C |
  | --- | --- | --- | --- | --- | --- | --- | --- | --- |
  | 1 | 7 | 20 | 7 | 20 | 5 | 20 | 5 | ∞ |
  | 2–4 | 7 | 20 | 7 | 20 | 5 | 1033 | 1/60 | ∞ |
  | 5+ | 5 | 20 | 5 | 20 | 5 | 1037 | 1/60 | ∞ |

* Every scatter↔chase switch, and every energizer, forces all ghosts that are outside the house and not eyes to
  **reverse** direction immediately. Leaving frightened mode does not reverse.
* **Frightened:** ghosts outside the house that are not eyes become frightened (in-house ghosts also turn blue).
  A ghost that has been eaten returns as a normal ghost even if the energizer is still active.

### 7.2 Targets (tile coordinates, maze space)

| Ghost | Color | Scatter target | Chase target |
| --- | --- | --- | --- |
| Blinky | red | (25, -3) | Pac-Man's tile |
| Pinky | pink | (2, -3) | 4 tiles ahead of Pac-Man. When Pac-Man faces up: 4 up **and 4 left** (arcade overflow bug). |
| Inky | cyan | (27, 32) | Take the tile 2 ahead of Pac-Man (facing up: 2 up and 2 left), draw the vector from Blinky's tile to it, and double it. |
| Clyde | orange | (0, 32) | Pac-Man's tile if Clyde's distance to Pac-Man ≥ 8 tiles, otherwise his scatter target. |

Eaten ghosts (eyes) target the house exit point `(13, 11)`.

### 7.3 Steering

* Ghosts move tile to tile and make a decision when they reach a **tile center**.
* Candidates: the four directions, excluding the reverse of the current direction, excluding walls and the door,
  and excluding **up** on the no-up-turn tiles while in scatter or chase.
* Scatter/chase/eyes: choose the candidate whose neighbor tile has the smallest **squared Euclidean distance** to
  the target. Ties are broken in the order **Up, Left, Down, Right**.
* Frightened: pick a pseudo-random direction from the seeded RNG; if it is not a candidate, try the next one in the
  order Up, Left, Down, Right (wrapping around) until a valid one is found.
* A forced reversal is applied immediately and replaces the pending decision.
* Ghosts on tunnel-slow tiles use the tunnel speed (except eyes).

### 7.4 Ghost house

* Blinky starts outside, facing left. Pinky, Inky and Clyde start inside and bob up and down by ±4 px at 50 % of
  the ghost speed until released.
* **Leaving:** move horizontally to `x = 112`, then up to `y = 92` (house exit point), then face left and become
  active in the current global mode.
* **Eyes returning:** on reaching the house exit point, move down to `y = 116` (house center), revive as a normal
  ghost, then leave the house immediately.
* **Release rules** (checked every tick, in the order Pinky → Inky → Clyde; only the first ghost still in the house
  is considered "preferred"):
  * Personal dot counters: each dot/energizer eaten increments the preferred ghost's counter. The ghost is released
    when its counter reaches its limit: Pinky 0; Inky 30 on level 1, else 0; Clyde 60 on level 1, 50 on level 2,
    else 0.
  * **Global counter after a death:** personal counters are disabled and a global counter starts at 0. Pinky leaves at
    7, Inky at 17, and when Clyde is inside at 32 the global counter is disabled and personal counters resume.
  * **Starvation timer:** if Pac-Man eats nothing for 4 s (levels 1–4) or 3 s (level 5+), the preferred ghost is
    released and the timer resets. The timer resets whenever a dot or energizer is eaten.

### 7.5 Collisions

Pac-Man collides with a ghost when both occupy the same tile (checked after Pac-Man moves and again after ghosts
move). Eyes and in-house ghosts are ignored. A frightened ghost is eaten (points, `GhostEaten` phase, becomes eyes);
otherwise Pac-Man dies (`Dying` phase).

## 8. Engine public API (`XamlMan.Core`)

The UI depends only on this surface. Additional members are fine; renaming these is not.

```csharp
public enum Direction { None, Up, Left, Down, Right }
public enum TileKind { Empty, Wall, Dot, Energizer, Door }
public enum GhostId { Blinky, Pinky, Inky, Clyde }
public enum GhostLook { Normal, Frightened, FrightenedFlash, Eyes }
public enum GamePhase { Attract, Ready, Playing, GhostEaten, Dying, LevelComplete, GameOver }
public enum FruitKind { Cherry, Strawberry, Peach, Apple, Melon, Galaxian, Bell, Key }

public sealed class Maze
{
    public const int Columns = 28;
    public const int Rows = 31;
    public const int TileSize = 8;
    public static IReadOnlyList<string> ClassicLayout { get; }
    public TileKind GetTile(int column, int row);   // current state (eaten dots become Empty)
    public int DotsRemaining { get; }               // dots + energizers
}

public sealed class PacMan
{
    public double X { get; }
    public double Y { get; }
    public Direction Facing { get; }
    public bool IsMoving { get; }
    public bool IsVisible { get; }
    public double DeathProgress { get; }   // 0 when alive, 0..1 during the death animation
    public double DistanceTravelled { get; } // total px, used to drive the chomp animation
}

public sealed class Ghost
{
    public GhostId Id { get; }
    public double X { get; }
    public double Y { get; }
    public Direction Facing { get; }
    public GhostLook Look { get; }
    public bool IsVisible { get; }
}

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
public sealed record LevelStarted(int Level) : GameEvent; // dots restored
public sealed record GameOverEvent : GameEvent;

public sealed class Game
{
    public const int TicksPerSecond = 60;
    public Game(int seed = 1980, int highScore = 0);
    public void StartNewGame();
    public void SetDesiredDirection(Direction direction);
    public void Tick();

    public GamePhase Phase { get; }
    public int Score { get; }
    public int HighScore { get; }
    public int Level { get; }             // 1-based
    public int LivesInReserve { get; }
    public Maze Maze { get; }
    public PacMan PacMan { get; }
    public IReadOnlyList<Ghost> Ghosts { get; }      // ordered Blinky, Pinky, Inky, Clyde
    public Fruit? ActiveFruit { get; }
    public ScorePopup? ActivePopup { get; }
    public IReadOnlyList<FruitKind> LevelFruits { get; } // up to 7, oldest first
    public bool MazeFlashOn { get; }
    public bool IsReadyTextVisible { get; }
    public bool IsGameOverTextVisible { get; }
    public IReadOnlyList<GameEvent> Events { get; }  // raised during the last Tick(); cleared at the start of each Tick()
    public long TickCount { get; }
}
```

The engine is deterministic: the same seed and the same sequence of `SetDesiredDirection`/`Tick` calls always
produce the same state. It must not allocate per tick in steady state beyond the (usually empty) event list.

## 9. Rendering (`XamlMan` app)

* The playfield is a fixed **224 × 288** logical canvas inside a `Viewbox` (`Stretch="Uniform"`), so 1 logical unit
  equals 1 arcade pixel on every platform. The maze is offset by 24 units vertically.
* Everything is XAML: walls are `Path` geometry generated from the maze layout, dots and energizers are `Ellipse`s,
  Pac-Man/ghosts/fruit are `UserControl`s composed of `Path`/`Ellipse` shapes with visual states and storyboards,
  text uses `TextBlock` with the *Press Start 2P* font.
* Sprites are 16 × 16 units, centered on the actor position (`Canvas.Left = X - 8`, `Canvas.Top = Y - 8 + 24`).
* The frame loop uses `CompositionTarget.Rendering` with a fixed-timestep accumulator, and only touches the
  properties that changed. A frame runs at most `Game.MaxTicksPerFrame` (15) ticks, a quarter of a second, so the
  game keeps real-time speed down to 4 fps; a longer stall is dropped instead of causing a spiral of death.
* Controls: arrow keys / WASD to steer, Enter or Space to start, P or Escape to pause. On touch devices swipes steer
  and a tap starts the game.
* The high score is persisted locally.

### Palette

| Resource key | Color | Use |
| --- | --- | --- |
| `ArcadeBackgroundColor` | `#000000` | background |
| `MazeWallColor` | `#2121DE` | maze walls |
| `MazeFlashColor` | `#DEDEFF` | level-complete flash |
| `GhostDoorColor` | `#FFB8DE` | ghost-house door |
| `DotColor` | `#FFB8AE` | dots and energizers |
| `PacManColor` | `#FFFF00` | Pac-Man |
| `BlinkyColor` | `#FF0000` | Blinky |
| `PinkyColor` | `#FFB8DE` | Pinky |
| `InkyColor` | `#00FFDE` | Inky |
| `ClydeColor` | `#FFB847` | Clyde |
| `FrightenedColor` | `#2121DE` | frightened ghost body |
| `FrightenedFlashColor` | `#DEDEDE` | flashing frightened ghost body |
| `GhostEyeWhiteColor` | `#DEDEFF` | eye whites |
| `GhostPupilColor` | `#2121DE` | pupils |
| `FrightenedFaceColor` | `#FFB8AE` | frightened face (mouth and eyes) |
| `ArcadeTextColor` | `#DEDEDE` | HUD labels |
| `ReadyTextColor` | `#FFFF00` | "READY!" |
| `GameOverTextColor` | `#FF0000` | "GAME OVER" |
