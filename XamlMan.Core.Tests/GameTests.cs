namespace XamlMan.Core.Tests;

public class GameTests
{
    /// <summary>Ticks from the collision to the next Ready (or GameOver): freeze, Pac-Man alone, collapse, hold.</summary>
    private const int DeathTicks = 240;

    [Test]
    public void NewGame_StartsInAttract()
    {
        Game game = new(seed: 1, highScore: 1234);

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Attract));
        Assert.That(game.Level, Is.EqualTo(1));
        Assert.That(game.Score, Is.EqualTo(0));
        Assert.That(game.HighScore, Is.EqualTo(1234));
        Assert.That(game.TickCount, Is.EqualTo(0));
        Assert.That(game.Maze.DotsRemaining, Is.EqualTo(244));
        Assert.That(game.Ghosts.Select(g => g.Id), Is.EqualTo(new[] { GhostId.Blinky, GhostId.Pinky, GhostId.Inky, GhostId.Clyde }));
        Assert.That(game.ActiveFruit, Is.Null);
        Assert.That(game.ActivePopup, Is.Null);
        Assert.That(game.IsReadyTextVisible, Is.False);
        Assert.That(game.IsGameOverTextVisible, Is.False);
        Assert.That(game.MazeFlashOn, Is.False);
        Assert.That(game.Events, Is.Empty);
    }

    [Test]
    public void Attract_NothingMoves()
    {
        Game game = new();
        game.SetDesiredDirection(Direction.Right);

        Tick(game, 200);

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Attract));
        Assert.That((game.PacMan.X, game.PacMan.Y), Is.EqualTo((112.0, 188.0)));
        Assert.That(game.Ghosts[0].X, Is.EqualTo(112.0));
        Assert.That(game.TickCount, Is.EqualTo(200));
    }

    [Test]
    public void StartNewGame_ShowsReadyForThreeSeconds_ThenPlays()
    {
        Game game = new();
        game.StartNewGame();

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
        Assert.That(game.IsReadyTextVisible, Is.True);
        Assert.That(game.LivesInReserve, Is.EqualTo(2));
        Assert.That(game.Level, Is.EqualTo(1));
        Assert.That(game.LevelFruits, Is.EqualTo(new[] { FruitKind.Cherry }));
        Assert.That(game.PacMan.IsVisible, Is.True);
        Assert.That(game.Ghosts, Has.All.Property(nameof(Ghost.IsVisible)).True);

        game.Tick();
        Assert.That(game.Events, Is.EqualTo(new GameEvent[] { new LevelStarted(1) }));

        Tick(game, 178);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
        Assert.That((game.PacMan.X, game.PacMan.Y), Is.EqualTo((112.0, 188.0)));

        game.Tick();
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
        Assert.That(game.IsReadyTextVisible, Is.False);

        game.Tick();
        Assert.That(game.PacMan.X, Is.LessThan(112.0));
    }

    [Test]
    public void Events_AreClearedAtStartOfEachTick()
    {
        Game game = new();
        game.StartNewGame();
        game.Tick();
        Assert.That(game.Events, Is.Not.Empty);

        game.Tick();

        Assert.That(game.Events, Is.Empty);
    }

    [Test]
    public void SetDesiredDirection_SteersPacMan()
    {
        Game game = StartPlaying();

        game.SetDesiredDirection(Direction.Right);
        game.Tick();

        Assert.That(game.PacMan.Facing, Is.EqualTo(Direction.Right));
    }

    [Test]
    public void EatingDot_Scores10_RaisesEvent_AndPausesOneTick()
    {
        Game game = StartPlaying();

        TickUntil(game, g => g.Events.OfType<DotEaten>().Any());

        Assert.That(game.Events, Has.Member(new DotEaten(12, 23)));
        Assert.That(game.Score, Is.EqualTo(10));
        Assert.That(game.Maze.GetTile(12, 23), Is.EqualTo(TileKind.Empty));

        double x = game.PacMan.X;
        game.Tick();
        Assert.That(game.PacMan.X, Is.EqualTo(x));
        game.Tick();
        Assert.That(game.PacMan.X, Is.LessThan(x));
    }

    [Test]
    public void EatingEnergizer_Scores50_FrightensAndReversesGhosts_AndPausesThreeTicks()
    {
        Game game = StartPlaying();
        Tick(game, 30);
        int score = game.Score;
        Ghost blinky = game.Ghosts[0];
        Assert.That(blinky.State, Is.EqualTo(GhostState.Active));
        double blinkyX = blinky.X;
        double blinkyY = blinky.Y;
        Direction blinkyFacing = blinky.Facing;

        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();

        Assert.That(game.Events, Has.Member(new EnergizerEaten(1, 3)));
        Assert.That(game.Score, Is.EqualTo(score + 50));
        Assert.That(game.Ghosts.Select(g => g.Look), Has.All.EqualTo(GhostLook.Frightened));
        Assert.That(MovedAlong(blinkyFacing, blinkyX, blinkyY, blinky), Is.LessThan(0));

        double x = game.PacMan.X;
        double y = game.PacMan.Y;
        Tick(game, 3);
        Assert.That((game.PacMan.X, game.PacMan.Y), Is.EqualTo((x, y)));
        game.Tick();
        Assert.That(game.PacMan.Y, Is.Not.EqualTo(y));
    }

    [Test]
    public void EatingGhosts_Scores200_400_800_1600()
    {
        Game game = StartPlaying();
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();

        int[] expected = [200, 400, 800, 1600];
        GhostId[] order = [GhostId.Blinky, GhostId.Pinky, GhostId.Inky, GhostId.Clyde];
        int score = game.Score;
        for (int i = 0; i < 4; i++)
        {
            Ghost ghost = game.Ghosts[(int)order[i]];
            Assert.That(ghost.Look, Is.EqualTo(GhostLook.Frightened));
            (double ghostX, double ghostY) = (game.PacMan.X, game.PacMan.Y);
            ghost.PlaceActive(ghostX, ghostY, Direction.Left);

            game.Tick();

            Assert.That(game.Phase, Is.EqualTo(GamePhase.GhostEaten));
            Assert.That(game.Events, Has.Member(new GhostEatenEvent(order[i], expected[i])));
            score += expected[i];
            Assert.That(game.Score, Is.EqualTo(score));
            Assert.That(game.ActivePopup, Is.EqualTo(new ScorePopup(expected[i], ghostX, ghostY)));
            Assert.That(game.PacMan.IsVisible, Is.False);
            Assert.That(ghost.IsVisible, Is.False);
            Assert.That(ghost.Look, Is.EqualTo(GhostLook.Eyes));

            Tick(game, 59);
            Assert.That(game.Phase, Is.EqualTo(GamePhase.GhostEaten));
            game.Tick();
            Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
            Assert.That(game.PacMan.IsVisible, Is.True);
            Assert.That(ghost.IsVisible, Is.True);
            Assert.That(game.ActivePopup, Is.Null);
        }
    }

    [Test]
    public void GhostPoints_ResetWithEachEnergizer()
    {
        Game game = StartPlaying();
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();
        EatGhost(game, GhostId.Blinky);
        EatGhost(game, GhostId.Pinky);

        PlacePacManOnEnergizer(game, 26, 3);
        game.Tick();
        Assert.That(game.Events, Has.Member(new EnergizerEaten(26, 3)));

        Assert.That(EatGhost(game, GhostId.Inky), Is.EqualTo(200));
    }

    [Test]
    public void EatenGhost_ReturnsAsNormalGhost_WhileFrightStillActive()
    {
        Game game = StartPlaying();
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();
        EatGhost(game, GhostId.Blinky);
        MovePacManToSafeSpot(game);
        Ghost blinky = game.Ghosts[0];

        TickUntil(game, _ => blinky.State == GhostState.Active, maxTicks: 300);

        Assert.That(game.Fright.IsActive, Is.True);
        Assert.That(blinky.Look, Is.EqualTo(GhostLook.Normal));
        Assert.That(game.Ghosts[(int)GhostId.Inky].Look, Is.Not.EqualTo(GhostLook.Normal));
    }

    [Test]
    public void GhostEaten_KeepsEarlierEyesMoving_AndFreezesEverythingElse()
    {
        Game game = StartPlaying();
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();
        EatGhost(game, GhostId.Blinky);
        MovePacManToSafeSpot(game);
        Ghost blinky = game.Ghosts[(int)GhostId.Blinky];
        Tick(game, 10);
        Assert.That(blinky.State, Is.EqualTo(GhostState.Eyes));

        Ghost pinky = game.Ghosts[(int)GhostId.Pinky];
        pinky.PlaceActive(game.PacMan.X, game.PacMan.Y, Direction.Left);
        game.Tick();
        Assert.That(game.Phase, Is.EqualTo(GamePhase.GhostEaten));

        (double eyesX, double eyesY) = (blinky.X, blinky.Y);
        (double pacX, double pacY) = (game.PacMan.X, game.PacMan.Y);
        (double eatenX, double eatenY) = (pinky.X, pinky.Y);
        Ghost clyde = game.Ghosts[(int)GhostId.Clyde];
        double clydeY = clyde.Y;

        Tick(game, 20);

        Assert.That((blinky.X, blinky.Y), Is.Not.EqualTo((eyesX, eyesY)));
        Assert.That((pinky.X, pinky.Y), Is.EqualTo((eatenX, eatenY)));
        Assert.That((game.PacMan.X, game.PacMan.Y), Is.EqualTo((pacX, pacY)));
        Assert.That(clyde.Y, Is.EqualTo(clydeY));
        Assert.That(game.Phase, Is.EqualTo(GamePhase.GhostEaten));
    }

    [TestCase(17)]
    [TestCase(19)]
    [TestCase(21)]
    public void Energizer_WithZeroFrightTime_ScoresAndReversesButDoesNotFrighten(int level)
    {
        Game game = new();
        game.StartNewGame(level);
        Tick(game, 180 + 30);
        Ghost blinky = game.Ghosts[0];
        (double x, double y, Direction facing) = (blinky.X, blinky.Y, blinky.Facing);
        int score = game.Score;

        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();

        Assert.That(game.Events, Has.Member(new EnergizerEaten(1, 3)));
        Assert.That(game.Score, Is.EqualTo(score + 50));
        Assert.That(game.Fright.IsActive, Is.False);
        Assert.That(game.Ghosts.Select(g => g.Look), Has.All.EqualTo(GhostLook.Normal));
        Assert.That(MovedAlong(facing, x, y, blinky), Is.LessThan(0));
    }

    [Test]
    public void FrightenedGhosts_ReturnToNormalWhenFrightEnds()
    {
        Game game = StartPlaying();
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();
        MovePacManToSafeSpot(game);

        // 6 s = 360 ticks, counting the energizer tick.
        Tick(game, 359);
        Assert.That(game.Ghosts[0].Look, Is.EqualTo(GhostLook.Frightened).Or.EqualTo(GhostLook.FrightenedFlash));

        game.Tick();
        Assert.That(game.Ghosts.Select(g => g.Look), Has.None.EqualTo(GhostLook.Frightened).And.None.EqualTo(GhostLook.FrightenedFlash));
    }

    [Test]
    public void FrightenedGhosts_FlashDuringLastTwoSeconds()
    {
        Game game = StartPlaying();
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();
        MovePacManToSafeSpot(game);

        // Steady blue for 4 s = 240 ticks, counting the energizer tick.
        bool flashed = false;
        for (int i = 0; i < 239; i++)
        {
            game.Tick();
            flashed |= game.Ghosts.Any(g => g.Look == GhostLook.FrightenedFlash);
        }

        Assert.That(flashed, Is.False);
        game.Tick();
        Assert.That(game.Ghosts[0].Look, Is.EqualTo(GhostLook.FrightenedFlash));
    }

    [Test]
    public void StarvationTimer_ReleasesNextGhostFourSecondsAfterLastDot()
    {
        Game game = StartPlaying();
        TickUntil(game, g => g.Events.OfType<DotEaten>().Any());
        MovePacManToSafeSpot(game);
        Ghost inky = game.Ghosts[(int)GhostId.Inky];

        Tick(game, 239);
        Assert.That(inky.State, Is.EqualTo(GhostState.InHouse));

        game.Tick();
        Assert.That(inky.State, Is.EqualTo(GhostState.Leaving));
    }

    [Test]
    public void ModeSwitch_ReversesActiveGhosts()
    {
        Game game = StartPlaying();
        MovePacManToSafeSpot(game);
        Tick(game, 419);
        Ghost blinky = game.Ghosts[0];
        Assert.That(game.Modes.Mode, Is.EqualTo(GhostMode.Scatter));
        (double x, double y, Direction facing) = (blinky.X, blinky.Y, blinky.Facing);

        game.Tick();

        Assert.That(game.Modes.Mode, Is.EqualTo(GhostMode.Chase));
        Assert.That(MovedAlong(facing, x, y, blinky), Is.LessThan(0));
    }

    [Test]
    public void Level1_ReleasesPinkyImmediately()
    {
        Game game = StartPlaying();
        game.Tick();
        Assert.That(game.Ghosts[(int)GhostId.Pinky].State, Is.EqualTo(GhostState.Leaving));
        Assert.That(game.Ghosts[(int)GhostId.Inky].State, Is.EqualTo(GhostState.InHouse));
    }

    [Test]
    public void ExtraLife_AwardedOnceAt10000()
    {
        Game game = StartPlaying();
        game.SetScoreForTest(9_990);

        TickUntil(game, g => g.Events.OfType<DotEaten>().Any());

        Assert.That(game.Score, Is.EqualTo(10_000));
        Assert.That(game.LivesInReserve, Is.EqualTo(3));
        Assert.That(game.Events, Has.Member(new ExtraLifeAwarded()));

        game.SetScoreForTest(19_990);
        TickUntil(game, g => g.Events.OfType<DotEaten>().Any());

        Assert.That(game.Score, Is.EqualTo(20_000));
        Assert.That(game.LivesInReserve, Is.EqualTo(3));
        Assert.That(game.Events.OfType<ExtraLifeAwarded>(), Is.Empty);
    }

    [Test]
    public void HighScore_FollowsScore()
    {
        Game game = new(highScore: 5);
        game.StartNewGame();
        Tick(game, 180);

        TickUntil(game, g => g.Events.OfType<DotEaten>().Any());

        Assert.That(game.HighScore, Is.EqualTo(10));
    }

    [Test]
    public void LevelComplete_FlashesMaze_ThenStartsNextLevelWithDotsRestored()
    {
        Game game = StartPlaying();
        EatLastDot(game);

        Assert.That(game.Phase, Is.EqualTo(GamePhase.LevelComplete));
        Assert.That(game.Events, Has.Member(new LevelCompleted(1)));

        List<bool> flash = new();
        for (int i = 0; i < 179; i++)
        {
            game.Tick();
            flash.Add(game.MazeFlashOn);
            Assert.That(game.Phase, Is.EqualTo(GamePhase.LevelComplete));
        }

        Assert.That(flash.Take(60), Has.All.False);
        Assert.That(flash.Skip(60).Take(12), Has.All.True);
        Assert.That(flash.Skip(72).Take(12), Has.All.False);
        Assert.That(flash.Skip(84).Take(12), Has.All.True);
        Assert.That(game.Ghosts.Select(g => g.IsVisible), Has.All.False);

        game.Tick();

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
        Assert.That(game.Level, Is.EqualTo(2));
        Assert.That(game.Events, Has.Member(new LevelStarted(2)));
        Assert.That(game.Maze.DotsRemaining, Is.EqualTo(244));
        Assert.That(game.MazeFlashOn, Is.False);
        Assert.That((game.PacMan.X, game.PacMan.Y), Is.EqualTo((112.0, 188.0)));
        Assert.That(game.Ghosts.Select(g => g.IsVisible), Has.All.True);
        Assert.That(game.LevelFruits, Is.EqualTo(new[] { FruitKind.Cherry, FruitKind.Strawberry }));

        Tick(game, 120);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
    }

    [Test]
    public void LevelFruits_ShowLastSevenLevels_OldestFirst()
    {
        Game game = StartPlaying();
        for (int i = 0; i < 8; i++)
        {
            CompleteLevel(game);
        }

        Assert.That(game.Level, Is.EqualTo(9));
        Assert.That(game.LevelFruits, Is.EqualTo(new[]
        {
            FruitKind.Peach, FruitKind.Peach, FruitKind.Apple, FruitKind.Apple, FruitKind.Melon, FruitKind.Melon, FruitKind.Galaxian,
        }));
    }

    [Test]
    public void Death_FreezesThenAnimates_ThenResetsActorsKeepingDots()
    {
        Game game = StartPlaying();
        Tick(game, 60);
        int dots = game.Maze.DotsRemaining;
        KillPacMan(game);

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Dying));
        Assert.That(game.Events, Has.Member(new PacManDied()));

        double pacX = game.PacMan.X;
        for (int i = 0; i < 59; i++)
        {
            game.Tick();
            Assert.That(game.Ghosts.Select(g => g.IsVisible), Has.All.True);
            Assert.That(game.PacMan.DeathProgress, Is.EqualTo(0));
            Assert.That(game.PacMan.X, Is.EqualTo(pacX));
        }

        game.Tick();
        Assert.That(game.Ghosts.Select(g => g.IsVisible), Has.All.False);

        // Pac-Man is alone and still for a second before he collapses.
        for (int i = 0; i < 60; i++)
        {
            game.Tick();
            Assert.That(game.PacMan.IsVisible, Is.True);
            Assert.That(game.PacMan.DeathProgress, Is.EqualTo(0));
        }

        double progress = 0;
        for (int i = 0; i < 89; i++)
        {
            game.Tick();
            Assert.That(game.PacMan.DeathProgress, Is.GreaterThan(progress).And.LessThan(1));
            progress = game.PacMan.DeathProgress;
        }

        game.Tick();
        Assert.That(game.PacMan.DeathProgress, Is.EqualTo(1));
        Assert.That(game.PacMan.IsVisible, Is.True);

        // The screen is then held empty for a moment before the next life starts.
        for (int i = 0; i < 29; i++)
        {
            game.Tick();
            Assert.That(game.Phase, Is.EqualTo(GamePhase.Dying));
            Assert.That(game.PacMan.IsVisible, Is.False);
        }

        game.Tick();

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
        Assert.That(game.PacMan.IsVisible, Is.True);
        Assert.That(game.LivesInReserve, Is.EqualTo(1));
        Assert.That(game.Maze.DotsRemaining, Is.EqualTo(dots));
        Assert.That((game.PacMan.X, game.PacMan.Y), Is.EqualTo((112.0, 188.0)));
        Assert.That(game.PacMan.DeathProgress, Is.EqualTo(0));
        Assert.That(game.PacMan.Facing, Is.EqualTo(Direction.Left));
        Assert.That(game.Ghosts.Select(g => g.IsVisible), Has.All.True);
        Assert.That(game.Ghosts[(int)GhostId.Pinky].State, Is.EqualTo(GhostState.InHouse));
        Assert.That(game.HouseRelease.IsGlobalCounterActive, Is.True);

        Tick(game, 119);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
        game.Tick();
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
    }

    [Test]
    public void Death_WithNoReserveLives_EndsGame()
    {
        Game game = StartPlaying();
        game.SetLivesInReserveForTest(0);
        KillPacMan(game);

        Tick(game, DeathTicks - 1);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Dying));
        Assert.That(game.PacMan.IsVisible, Is.False);
        game.Tick();

        Assert.That(game.Phase, Is.EqualTo(GamePhase.GameOver));
        Assert.That(game.Events, Has.Member(new GameOverEvent()));
        Assert.That(game.IsGameOverTextVisible, Is.True);

        int score = game.Score;
        Tick(game, 100);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.GameOver));
        Assert.That(game.Score, Is.EqualTo(score));

        game.StartNewGame();
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
        Assert.That(game.Score, Is.EqualTo(0));
        Assert.That(game.Level, Is.EqualTo(1));
        Assert.That(game.LivesInReserve, Is.EqualTo(2));
        Assert.That(game.IsGameOverTextVisible, Is.False);
    }

    [Test]
    public void LosingAllLives_EndsGame()
    {
        Game game = StartPlaying();
        for (int life = 0; life < 3; life++)
        {
            KillPacMan(game);
            Tick(game, DeathTicks);
            if (life < 2)
            {
                Assert.That(game.Phase, Is.EqualTo(GamePhase.Ready));
                Tick(game, 120);
            }
        }

        Assert.That(game.Phase, Is.EqualTo(GamePhase.GameOver));
    }

    [Test]
    public void CollisionsIgnoreEyesAndHouseGhosts()
    {
        Game game = StartPlaying();
        Ghost blinky = game.Ghosts[0];
        blinky.PlaceActive(Maze.TileCenter(1), Maze.TileCenter(5), Direction.Down);
        blinky.BecomeEyes();
        game.PacMan.PlaceAt(Maze.TileCenter(1), Maze.TileCenter(5), Direction.Down, moving: false);

        game.Tick();

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
    }

    [Test]
    public void LeavingGhostAboveTheDoor_KillsPacMan()
    {
        Game game = StartPlaying();
        ParkBlinkyFarAway(game);
        game.PacMan.PlaceAt(Maze.TileCenter(14), Maze.TileCenter(11), Direction.Left, moving: false);
        Ghost pinky = game.Ghosts[(int)GhostId.Pinky];

        TickUntil(game, g => g.Phase != GamePhase.Playing, maxTicks: 100);

        Assert.That(game.Phase, Is.EqualTo(GamePhase.Dying));
        Assert.That(pinky.State, Is.EqualTo(GhostState.Leaving));
        Assert.That(pinky.Tile, Is.EqualTo(new TileCoord(14, 11)));
    }

    [Test]
    public void FrightenedLeavingGhostAboveTheDoor_IsEaten_AndReturnsThroughTheHouse()
    {
        Game game = StartPlaying();
        ParkBlinkyFarAway(game);
        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();
        Ghost pinky = game.Ghosts[(int)GhostId.Pinky];
        Assert.That((pinky.State, pinky.Look), Is.EqualTo((GhostState.Leaving, GhostLook.Frightened)));
        game.PacMan.PlaceAt(Maze.TileCenter(14), Maze.TileCenter(11), Direction.Left, moving: false);

        TickUntil(game, g => g.Phase != GamePhase.Playing, maxTicks: 100);

        Assert.That(game.Phase, Is.EqualTo(GamePhase.GhostEaten));
        Assert.That(game.Events, Has.Member(new GhostEatenEvent(GhostId.Pinky, 200)));
        Assert.That(pinky.Y, Is.GreaterThan(Ghost.HouseExitY).And.LessThan(96));
        Assert.That(pinky.Look, Is.EqualTo(GhostLook.Eyes));

        Tick(game, 60);
        MovePacManToSafeSpot(game);
        double lowest = pinky.Y;
        TickUntil(game, _ =>
        {
            Assert.That(pinky.X, Is.EqualTo(Ghost.HouseExitX));
            lowest = Math.Max(lowest, pinky.Y);
            return pinky.State == GhostState.Active;
        }, maxTicks: 300);

        Assert.That(lowest, Is.EqualTo(Ghost.HouseCenterY));
        Assert.That((pinky.Y, pinky.Look), Is.EqualTo((Ghost.HouseExitY, GhostLook.Normal)));
        Assert.That(game.Fright.IsActive, Is.True);
    }

    [Test]
    public void DesiredDirection_SetBeforeNewGame_IsKept()
    {
        Game game = new();
        game.SetDesiredDirection(Direction.Right);
        game.StartNewGame();
        Tick(game, 180);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));

        game.Tick();

        Assert.That(game.PacMan.Facing, Is.EqualTo(Direction.Right));
        Assert.That(game.PacMan.X, Is.GreaterThan(PacMan.StartX));
    }

    [Test]
    public void DesiredDirection_SetWhileDying_IsKeptForTheNextLife()
    {
        Game game = StartPlaying();
        KillPacMan(game);
        game.SetDesiredDirection(Direction.Right);
        Tick(game, DeathTicks + 120);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
        Assert.That(game.PacMan.Facing, Is.EqualTo(Direction.Left));

        game.Tick();

        Assert.That(game.PacMan.Facing, Is.EqualTo(Direction.Right));
    }

    [Test]
    public void DesiredDirection_SetDuringLevelComplete_IsKeptForTheNextLevel()
    {
        Game game = StartPlaying();
        EatLastDot(game);
        game.SetDesiredDirection(Direction.Right);
        Tick(game, 180 + 120);
        Assert.That((game.Phase, game.Level), Is.EqualTo((GamePhase.Playing, 2)));

        game.Tick();

        Assert.That(game.PacMan.Facing, Is.EqualTo(Direction.Right));
    }

    [Test]
    public void Fruit_StaysForItsWholeRolledLifetime()
    {
        Game game = StartPlaying();
        game.Maze.ClearDotsExcept(244 - 69);
        (int column, int row) = FindDot(game.Maze);
        game.PacMan.PlaceAt(Maze.TileCenter(column), Maze.TileCenter(row), Direction.Left, moving: false);
        game.Tick();
        Assert.That(game.ActiveFruit, Is.Not.Null);
        int lifetime = game.Fruits.LifetimeTicks;
        MovePacManToSafeSpot(game);

        int ticksVisible = 1;
        for (int i = 0; i < 700 && game.ActiveFruit is not null; i++)
        {
            game.Tick();
            if (game.ActiveFruit is not null)
            {
                ticksVisible++;
            }
        }

        Assert.That(lifetime, Is.InRange(540, 600));
        Assert.That(ticksVisible, Is.EqualTo(lifetime));
    }

    [Test]
    public void Fruit_AppearsAt70Dots_AndCanBeEaten()
    {
        Game game = StartPlaying();
        game.Maze.ClearDotsExcept(244 - 69);

        TickUntil(game, g => g.Events.OfType<DotEaten>().Any());

        Assert.That(game.ActiveFruit, Is.EqualTo(new Fruit(FruitKind.Cherry, 112, 140, 100)));

        int score = game.Score;
        game.PacMan.PlaceAt(112, 140, Direction.Left, moving: true);
        game.Tick();

        Assert.That(game.Events, Has.Member(new FruitEaten(FruitKind.Cherry, 100)));
        Assert.That(game.Score, Is.EqualTo(score + 100));
        Assert.That(game.ActiveFruit, Is.Null);
        Assert.That(game.ActivePopup, Is.EqualTo(new ScorePopup(100, 112, 140)));

        MovePacManToSafeSpot(game);
        Tick(game, 119);
        Assert.That(game.ActivePopup, Is.Not.Null);
        game.Tick();
        Assert.That(game.ActivePopup, Is.Null);
    }

    [Test]
    public void Fruit_AppearsAgainAt170Dots()
    {
        Game game = StartPlaying();
        game.Maze.ClearDotsExcept(244 - 169);
        (int column, int row) = FindDot(game.Maze);
        game.PacMan.PlaceAt(Maze.TileCenter(column), Maze.TileCenter(row), Direction.Left, moving: false);

        game.Tick();

        Assert.That(game.Events, Has.Member(new DotEaten(column, row)));
        Assert.That(game.Maze.DotsEaten, Is.EqualTo(170));
        Assert.That(game.ActiveFruit, Is.Not.Null);
    }

    [Test]
    public void CruiseElroy_ActivatesAtDotThresholds()
    {
        Game game = StartPlaying();
        Assert.That(game.ElroyLevel, Is.EqualTo(0));

        game.Maze.ClearDotsExcept(20);
        Assert.That(game.ElroyLevel, Is.EqualTo(1));

        game.Maze.ClearDotsExcept(10);
        Assert.That(game.ElroyLevel, Is.EqualTo(2));
    }

    [Test]
    public void CruiseElroy_ChasesDuringScatter()
    {
        Game game = StartPlaying();
        Ghost blinky = game.Ghosts[0];
        Assert.That(game.Modes.Mode, Is.EqualTo(GhostMode.Scatter));
        Assert.That(game.TargetFor(blinky), Is.EqualTo(new TileCoord(25, -3)));

        game.Maze.ClearDotsExcept(20);

        Assert.That(game.TargetFor(blinky), Is.EqualTo(game.PacMan.Tile));
    }

    [Test]
    public void CruiseElroy_SpeedsUpBlinky()
    {
        Game game = StartPlaying();
        Ghost blinky = game.Ghosts[0];
        blinky.PlaceActive(Maze.TileCenter(6), Maze.TileCenter(5), Direction.Right);
        double normal = game.SpeedFor(blinky);

        game.Maze.ClearDotsExcept(10);

        Assert.That(normal, Is.EqualTo(0.75 * LevelTable.FullSpeedPixelsPerTick).Within(1e-9));
        Assert.That(game.SpeedFor(blinky), Is.EqualTo(0.85 * LevelTable.FullSpeedPixelsPerTick).Within(1e-9));
    }

    [Test]
    public void CruiseElroy_SuspendedAfterDeathUntilClydeLeaves()
    {
        Game game = StartPlaying();
        game.Maze.ClearDotsExcept(10);
        KillPacMan(game);
        Tick(game, DeathTicks + 120);

        Assert.That(game.ElroyLevel, Is.EqualTo(0));

        Ghost clyde = game.Ghosts[(int)GhostId.Clyde];
        MovePacManToSafeSpot(game);
        TickUntil(game, _ => clyde.State == GhostState.Active, maxTicks: 3000);

        Assert.That(game.ElroyLevel, Is.EqualTo(2));
    }

    [Test]
    public void GhostSpeeds_FollowStateAndTile()
    {
        Game game = StartPlaying();
        Ghost blinky = game.Ghosts[0];
        double unit = LevelTable.FullSpeedPixelsPerTick;

        blinky.PlaceActive(Maze.TileCenter(2), Maze.TileCenter(14), Direction.Left);
        Assert.That(game.SpeedFor(blinky), Is.EqualTo(0.40 * unit).Within(1e-9));

        blinky.PlaceActive(Maze.TileCenter(6), Maze.TileCenter(5), Direction.Left);
        blinky.Frighten();
        Assert.That(game.SpeedFor(blinky), Is.EqualTo(0.50 * unit).Within(1e-9));

        blinky.BecomeEyes();
        Assert.That(game.SpeedFor(blinky), Is.EqualTo(1.50 * unit).Within(1e-9));

        blinky.PlaceActive(Maze.TileCenter(2), Maze.TileCenter(14), Direction.Left);
        blinky.BecomeEyes();
        Assert.That(game.SpeedFor(blinky), Is.EqualTo(1.50 * unit).Within(1e-9));
    }

    [Test]
    public void PacManSpeed_UsesFrightSpeedDuringFright()
    {
        Game game = StartPlaying();
        double unit = LevelTable.FullSpeedPixelsPerTick;
        Assert.That(game.PacManSpeed, Is.EqualTo(0.80 * unit).Within(1e-9));

        PlacePacManOnEnergizer(game, 1, 3);
        game.Tick();

        Assert.That(game.PacManSpeed, Is.EqualTo(0.90 * unit).Within(1e-9));
    }

    [Test]
    public void Determinism_SameSeedAndInputs_ProduceIdenticalState()
    {
        Assert.That(PlayScripted(seed: 99, inputSeed: 5, ticks: 30_000), Is.EqualTo(PlayScripted(seed: 99, inputSeed: 5, ticks: 30_000)));
    }

    [Test]
    public void Tick_DoesNotAllocateInSteadyState()
    {
        Game game = StartPlaying();
        game.Maze.ClearDotsExcept(1);
        MovePacManToSafeSpot(game);
        Tick(game, 600);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300 && game.Phase == GamePhase.Playing; i++)
        {
            game.Tick();
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.EqualTo(0));
    }

    internal static Game StartPlaying(int seed = 1980)
    {
        Game game = new(seed);
        game.StartNewGame();
        Tick(game, 180);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
        return game;
    }

    internal static void Tick(Game game, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            game.Tick();
        }
    }

    private static void TickUntil(Game game, Func<Game, bool> condition, int maxTicks = 1000)
    {
        for (int i = 0; i < maxTicks; i++)
        {
            game.Tick();
            if (condition(game))
            {
                return;
            }
        }

        Assert.Fail($"Condition not met within {maxTicks} ticks.");
    }

    /// <summary>Parks Pac-Man on (2, 11), an empty tile outside the maze that no ghost can reach.</summary>
    internal static void MovePacManToSafeSpot(Game game) =>
        game.PacMan.PlaceAt(Maze.TileCenter(2), Maze.TileCenter(11), Direction.Left, moving: false);

    /// <summary>Puts Blinky just off a tile center on the bottom corridor, so reversals keep him on it.</summary>
    private static void ParkBlinkyFarAway(Game game) =>
        game.Ghosts[(int)GhostId.Blinky].PlaceActive(Maze.TileCenter(10) - 2, Maze.TileCenter(29), Direction.Left);

    private static (int Column, int Row) FindDot(Maze maze)
    {
        for (int row = 0; row < Maze.Rows; row++)
        {
            for (int column = 0; column < Maze.Columns; column++)
            {
                if (maze.GetTile(column, row) == TileKind.Dot)
                {
                    return (column, row);
                }
            }
        }

        throw new InvalidOperationException("No dots left.");
    }

    private static void PlacePacManOnEnergizer(Game game, int column, int row) =>
        game.PacMan.PlaceAt(Maze.TileCenter(column), Maze.TileCenter(row) + 2, Direction.Up, moving: true);

    private static int EatGhost(Game game, GhostId id)
    {
        Ghost ghost = game.Ghosts[(int)id];
        ghost.PlaceActive(game.PacMan.X, game.PacMan.Y, Direction.Left);
        game.Tick();
        Assert.That(game.Phase, Is.EqualTo(GamePhase.GhostEaten));
        int points = game.Events.OfType<GhostEatenEvent>().Single().Points;
        Tick(game, 60);
        return points;
    }

    private static void KillPacMan(Game game)
    {
        Ghost blinky = game.Ghosts[0];
        blinky.EndFright();
        blinky.PlaceActive(game.PacMan.X, game.PacMan.Y, Direction.Left);
        game.PacMan.PlaceAt(game.PacMan.X, game.PacMan.Y, game.PacMan.Facing, moving: false);
        game.Tick();
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Dying));
    }

    private static void EatLastDot(Game game)
    {
        game.Maze.ClearDotsExcept(1);
        Assert.That(game.Maze.GetTile(26, 29), Is.EqualTo(TileKind.Dot));
        game.PacMan.PlaceAt(Maze.TileCenter(26), Maze.TileCenter(29) - 2, Direction.Down, moving: true);
        game.Tick();
    }

    private static void CompleteLevel(Game game)
    {
        EatLastDot(game);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.LevelComplete));
        Tick(game, 180 + 120);
        Assert.That(game.Phase, Is.EqualTo(GamePhase.Playing));
    }

    /// <summary>Signed distance the ghost moved along <paramref name="facing"/> since (x, y).</summary>
    private static double MovedAlong(Direction facing, double x, double y, Ghost ghost) =>
        ((ghost.X - x) * facing.DeltaX()) + ((ghost.Y - y) * facing.DeltaY());

    private static string PlayScripted(int seed, int inputSeed, int ticks)
    {
        Game game = new(seed);
        GameRandom input = new(inputSeed);
        Direction[] directions = [Direction.Up, Direction.Left, Direction.Down, Direction.Right];
        System.Text.StringBuilder log = new();
        game.StartNewGame();
        for (int i = 0; i < ticks; i++)
        {
            if (i % 13 == 0)
            {
                game.SetDesiredDirection(directions[input.Next(4)]);
            }

            if (game.Phase == GamePhase.GameOver)
            {
                game.StartNewGame();
            }

            game.Tick();
            if (i % 500 == 0 || i == ticks - 1)
            {
                log.AppendLine(Snapshot(game));
            }
        }

        return log.ToString();
    }

    internal static string Snapshot(Game game)
    {
        System.Text.StringBuilder s = new();
        s.Append($"{game.TickCount} {game.Phase} L{game.Level} S{game.Score} H{game.HighScore} R{game.LivesInReserve} D{game.Maze.DotsRemaining} ");
        s.Append($"P({game.PacMan.X:R},{game.PacMan.Y:R},{game.PacMan.Facing},{game.PacMan.IsMoving},{game.PacMan.DeathProgress:R}) ");
        foreach (Ghost ghost in game.Ghosts)
        {
            s.Append($"G({ghost.X:R},{ghost.Y:R},{ghost.Facing},{ghost.Look},{ghost.State}) ");
        }

        s.Append($"F({game.ActiveFruit}) U({game.ActivePopup})");
        return s.ToString();
    }
}
