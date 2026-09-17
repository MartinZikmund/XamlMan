# XAML-MAN

[![CI](https://github.com/MartinZikmund/XamlMan/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/MartinZikmund/XamlMan/actions/workflows/ci.yml)
[![Deploy to GitHub Pages](https://github.com/MartinZikmund/XamlMan/actions/workflows/deploy-pages.yml/badge.svg?branch=main)](https://github.com/MartinZikmund/XamlMan/actions/workflows/deploy-pages.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A faithful Pac-Man clone rendered entirely in XAML, running on Windows (WinAppSDK), macOS, Linux, WebAssembly, Android and iOS with [Uno Platform](https://platform.uno).

**[Play in the browser](https://martinzikmund.github.io/XamlMan/)**

## Features

- **Arcade-accurate ghost AI.** Blinky, Pinky, Inky and Clyde each have their own chase personality and scatter corner, switch between scatter, chase and frightened modes on the arcade schedule, and reverse direction when scatter and chase alternate or an energizer is eaten.
- **The classic targeting quirks.** Pinky and Inky reproduce the original "facing up" overflow bug, Inky doubles the vector from Blinky, Clyde retreats when he gets close, and ghosts cannot turn upward on the four restricted tiles next to the ghost house exit and Pac-Man's starting position.
- **Ghost house logic.** Personal dot counters, the global counter after losing a life and the starvation timer decide when each ghost leaves the house.
- **Cornering.** Pac-Man can pre-turn and post-turn around corners, cutting them just like in the arcade.
- **Cruise Elroy.** Blinky speeds up and keeps chasing during scatter as the maze empties.
- **Fruit.** Cherry, strawberry, peach, apple, melon, Galaxian, bell and key, each appearing twice per level.
- **Level progression tables.** Pac-Man and ghost speeds, tunnel slowdown, frightened time, flash counts, Elroy thresholds and fruit follow the arcade tables level by level.
- **High score persistence.** The high score is saved locally on every platform.
- **Deterministic, unit-tested engine.** The game logic runs at a fixed 60 ticks per second in a UI-independent library covered by unit tests.

## Rendered entirely in XAML

XAML-MAN does not use any bitmaps, sprite sheets or immediate-mode drawing. Everything on screen is built from standard XAML elements:

- **Maze.** The walls are `Path` geometry generated from the 28 × 31 tile layout of the maze. Dots and energizers are `Ellipse` elements.
- **Sprites.** Pac-Man, the ghosts and the fruit are `UserControl`s composed of `Path` and `Ellipse` shapes, animated with visual states and storyboards.
- **Text.** The HUD, score popups and messages are `TextBlock`s using the *Press Start 2P* font.
- **Scaling.** The playfield is a fixed 224 × 288 logical canvas, matching the arcade resolution, placed inside a `Viewbox`, so it scales crisply to any window or screen size.

The frame loop uses `CompositionTarget.Rendering` with a fixed-timestep accumulator and only updates the properties that changed.

## Controls

| Action | Keyboard | Touch |
| --- | --- | --- |
| Steer | Arrow keys or W A S D | Swipe |
| Start game | Enter or Space | Tap |
| Pause / resume | P or Escape | |

## Supported targets

| Platform | Target framework | Build host |
| --- | --- | --- |
| Windows (Windows App SDK) | `net10.0-windows10.0.26100` | Windows |
| Desktop: Windows, macOS, Linux (Skia) | `net10.0-desktop` | Windows, macOS, Linux |
| WebAssembly | `net10.0-browserwasm` | Windows, macOS, Linux |
| Android | `net10.0-android` | Windows, macOS, Linux |
| iOS | `net10.0-ios` | macOS with Xcode |

## Building and running

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- The workloads and tools for the platforms you want to build. The easiest way to install them is [uno-check](https://aka.platform.uno/uno-check):

  ```shell
  dotnet tool install -g uno.check
  uno-check
  ```

  Android builds also require a JDK (17 or later) and the Android SDK. iOS builds require a Mac with a matching version of Xcode.

### Run the app

Run the commands from the `XamlMan` folder (the app project):

```shell
cd XamlMan
```

| Target | Command |
| --- | --- |
| Desktop (Windows, macOS, Linux) | `dotnet run -f net10.0-desktop` |
| WebAssembly | `dotnet run -f net10.0-browserwasm` |
| Windows App SDK | `dotnet run -f net10.0-windows10.0.26100 -p:WindowsPackageType=None` |
| Android (emulator or device) | `dotnet run -f net10.0-android` |
| iOS (simulator, on macOS) | `dotnet run -f net10.0-ios` |

The WebAssembly command starts a local development server and opens the game in your browser. The Windows App SDK head can also be launched as a packaged app from Visual Studio.

### Building a single target

The app project multi-targets all platforms, so restoring it normally requires every platform workload. To build just one target, set `OverrideTargetFramework`:

```shell
dotnet build XamlMan/XamlMan.csproj -f net10.0-desktop -p:OverrideTargetFramework=net10.0-desktop
```

### Run the tests

From the repository root:

```shell
dotnet test XamlMan.Core.Tests
```

## Project structure

| Path | Description |
| --- | --- |
| [`XamlMan.Core`](XamlMan.Core) | Pure .NET game engine: maze, movement, ghost AI, level tables, scoring and game flow. No UI dependencies. |
| [`XamlMan.Core.Tests`](XamlMan.Core.Tests) | NUnit tests for the engine. |
| [`XamlMan`](XamlMan) | Uno Platform single-project app that renders the game in XAML and handles input and persistence. |
| [`docs/game-spec.md`](docs/game-spec.md) | The game specification: coordinate system, timing, level tables, AI rules, engine API and rendering guidelines. |

## Credits

- **[Press Start 2P](https://fonts.google.com/specimen/Press+Start+2P)** font by CodeMan38, licensed under the SIL Open Font License 1.1.
- **[The Pac-Man Dossier](https://www.gamedeveloper.com/design/the-pac-man-dossier)** by Jamey Pittman, the reference for the arcade game mechanics. No code or other material from it is used.
- Built with **[Uno Platform](https://platform.uno)** and **.NET**.

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for license details.

## License

The source code is licensed under the [MIT License](LICENSE). Third-party assets remain under their own licenses.

## Disclaimer

PAC-MAN is a trademark of Bandai Namco Entertainment Inc. XAML-MAN is a non-commercial, educational fan project. It is not affiliated with, sponsored by or endorsed by Bandai Namco Entertainment Inc.
