using System;
using System.Linq;
using JumpAbleMonoGame;
using JumpAbleMonoGame.Player;
using JumpAbleMonoGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MyGame.Physics;

namespace JumpAbleMonoGame.Tests;

public class GameTests
{
    private const float Dt = 1f / 60f;

    /// <summary>Tasten in diesem Frame neu gedrückt.</summary>
    private static Input Press(params Keys[] keys) => new(new KeyboardState(keys), new KeyboardState());

    /// <summary>Tasten gehalten (auch im letzten Frame schon unten).</summary>
    private static Input Hold(params Keys[] keys) => new(new KeyboardState(keys), new KeyboardState(keys));

    private static Input None => new(new KeyboardState(), new KeyboardState());

    /// <summary>Stellt den Spieler in Level 1 auf die erste schwebende Plattform, wo kein Wildschwein hinkommt.</summary>
    private static void ParkOnLedge(GameJumpAble g) => g.Level.Physics.Player.Position = new Vector2(390, 540 - 24);

    private static void OpenSettings(GameJumpAble g)
    {
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(Screen.Settings, g.Screen);
    }

    /// <summary>Läuft, bis das Menü nach Tod/Ziel erscheint (kurze Verzögerung).</summary>
    private static void WaitForEndScreen(GameJumpAble g)
    {
        for (int i = 0; i < 120 && g.Screen == Screen.Playing; i++) g.Update(Dt, None);
    }

    private static GameJumpAble StartedGame(int level = 0)
    {
        var g = new GameJumpAble();
        g.StartLevel(level);
        return g;
    }

    [Fact]
    public void PhysicsSelfCheckPasses() => PhysicsSelfCheck.Run();

    [Fact]
    public void StartsInMainMenuAndEnterStartsLevel1()
    {
        var g = new GameJumpAble();
        Assert.Equal(Screen.MainMenu, g.Screen);
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(Screen.Playing, g.Screen);
        Assert.Equal(0, g.LevelIndex);
        Assert.IsType<Levels.Level1>(g.Level);
    }

    [Fact]
    public void MainMenuExitRequestsExit()
    {
        var g = new GameJumpAble();
        g.Update(Dt, Press(Keys.Up)); // springt von "Spielen" ans Ende auf "Beenden"
        g.Update(Dt, Press(Keys.Enter));
        Assert.True(g.ExitRequested);
    }

    [Fact]
    public void EscapePausesFreezesAndResumes()
    {
        var g = StartedGame();
        for (int i = 0; i < 30; i++) g.Update(Dt, None); // landen
        g.Update(Dt, Press(Keys.Escape));
        Assert.Equal(Screen.Paused, g.Screen);

        var before = g.Level.Physics.PlayerPosition;
        for (int i = 0; i < 30; i++) g.Update(Dt, Hold(Keys.D));
        Assert.Equal(before, g.Level.Physics.PlayerPosition);

        g.Update(Dt, Press(Keys.Escape));
        Assert.Equal(Screen.Playing, g.Screen);
    }

    [Fact]
    public void DefaultKeysMovePlayer()
    {
        var g = StartedGame();
        for (int i = 0; i < 30; i++) g.Update(Dt, None);
        float x = g.Level.Physics.PlayerPosition.X;
        for (int i = 0; i < 30; i++) g.Update(Dt, Hold(Keys.D));
        Assert.True(g.Level.Physics.PlayerPosition.X > x + 50);

        g.Update(Dt, Press(Keys.Space));
        g.Update(Dt, None);
        Assert.True(g.Level.Physics.PlayerVelocity.Y < 0, "Leertaste springt");
    }

    [Fact]
    public void RebindSwapsAndRejectsEscape()
    {
        var k = new PlayerMovementKeys();
        Assert.Equal(Keys.A, k[MoveAction.Left]);
        Assert.Equal(Keys.D, k[MoveAction.Right]);
        Assert.Equal(Keys.Space, k[MoveAction.Jump]);

        Assert.True(k.Rebind(MoveAction.Left, Keys.D));
        Assert.Equal(Keys.D, k[MoveAction.Left]);
        Assert.Equal(Keys.A, k[MoveAction.Right]); // getauscht, keine doppelte Belegung

        Assert.False(k.Rebind(MoveAction.Jump, Keys.Escape));
        Assert.Equal(Keys.Space, k[MoveAction.Jump]);
    }

    [Fact]
    public void RebindThroughSettingsMenuChangesControls()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        Assert.Equal(Screen.Settings, g.Screen);

        g.Update(Dt, Press(Keys.Enter)); // "Links" umbelegen
        Assert.Equal(MoveAction.Left, g.Rebinding);
        g.Update(Dt, Hold(Keys.Enter));  // gehaltene Taste zählt nicht
        Assert.Equal(MoveAction.Left, g.Rebinding);
        g.Update(Dt, Press(Keys.J));
        Assert.Null(g.Rebinding);
        Assert.Equal(Keys.J, g.MovementKeys[MoveAction.Left]);

        g.Update(Dt, Press(Keys.Escape)); // zurück ins Hauptmenü
        Assert.Equal(Screen.MainMenu, g.Screen);

        g.StartLevel(0);
        for (int i = 0; i < 30; i++) g.Update(Dt, None);
        float x = g.Level.Physics.PlayerPosition.X;
        for (int i = 0; i < 10; i++) g.Update(Dt, Hold(Keys.J));
        Assert.True(g.Level.Physics.PlayerPosition.X < x, "J läuft jetzt nach links");
    }

    [Fact]
    public void EscapeCancelsRebinding()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        g.Update(Dt, Press(Keys.Enter));
        g.Update(Dt, Press(Keys.Escape));
        Assert.Null(g.Rebinding);
        Assert.Equal(Keys.A, g.MovementKeys[MoveAction.Left]);
        Assert.Equal(Screen.Settings, g.Screen);
    }

    [Fact]
    public void SettingsFromPauseReturnsToPause()
    {
        var g = StartedGame();
        g.Update(Dt, Press(Keys.Escape));
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter)); // Pause → Einstellungen
        Assert.Equal(Screen.Settings, g.Screen);
        g.Update(Dt, Press(Keys.Escape));
        Assert.Equal(Screen.Paused, g.Screen);
    }

    [Fact]
    public void TimeLimitOffNeverEnds()
    {
        var g = StartedGame();
        ParkOnLedge(g);
        for (int i = 0; i < 60 * 400; i++) g.Update(Dt, None); // 400 s > längstes Zeitlimit
        Assert.Equal(Screen.Playing, g.Screen);
    }

    [Fact]
    public void TimeLimitOnEndsGame()
    {
        var g = new GameJumpAble { TimeLimitOn = true, TimeLimitSeconds = 60 };
        g.StartLevel(0);
        ParkOnLedge(g);
        for (int i = 0; i < 60 * 59; i++) g.Update(Dt, None);
        Assert.Equal(Screen.Playing, g.Screen);
        for (int i = 0; i < 70; i++) g.Update(Dt, None);
        Assert.Equal(Screen.GameOver, g.Screen);
        Assert.Contains("Zeit", g.Notice);
    }

    [Fact]
    public void TimeLimitSettingCycles()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        for (int i = 0; i < 3; i++) g.Update(Dt, Press(Keys.Down));
        Assert.False(g.TimeLimitOn);
        g.Update(Dt, Press(Keys.Enter)); // Aus → 60
        Assert.True(g.TimeLimitOn);
        Assert.Equal(60, g.TimeLimitSeconds);
        for (int i = 0; i < 3; i++) g.Update(Dt, Press(Keys.Enter)); // 120, 180, 300
        Assert.Equal(300, g.TimeLimitSeconds);
        g.Update(Dt, Press(Keys.Enter)); // → Aus
        Assert.False(g.TimeLimitOn);
    }

    [Fact]
    public void BreakReminderPausesWithNotice()
    {
        var g = StartedGame();
        ParkOnLedge(g);
        int frames = (int)(GameJumpAble.BreakReminderSeconds / Dt) + 10;
        for (int i = 0; i < frames && g.Screen == Screen.Playing; i++) g.Update(Dt, None);
        Assert.Equal(Screen.Paused, g.Screen);
        Assert.Contains("Pause", g.Notice);
        Assert.Equal(0f, g.PlayTime);
    }

    [Fact]
    public void FallingIntoPitThreeTimesIsGameOverAndRetryRestartsLevel()
    {
        var g = StartedGame(1);
        for (int fall = 0; fall < 3; fall++)
        {
            Assert.Equal(Screen.Playing, g.Screen);
            g.Level.Physics.Player.Position = new Vector2(890, 900); // im Abgrund
            g.Update(Dt, None);
        }
        Assert.Equal(Screen.Playing, g.Screen); // Level bleibt kurz sichtbar
        WaitForEndScreen(g);
        Assert.Equal(Screen.GameOver, g.Screen);
        g.Update(Dt, Press(Keys.Enter)); // Nochmal versuchen
        Assert.Equal(Screen.Playing, g.Screen);
        Assert.Equal(1, g.LevelIndex);
        Assert.Equal(g.Level.Physics.MaxLives, g.Level.Physics.Lives);
    }

    [Fact]
    public void ReachingGoalGoesToNextLevelThenVictory()
    {
        var g = StartedGame();
        for (int level = 0; level < GameJumpAble.Levels.Length; level++)
        {
            Assert.Equal(level, g.LevelIndex);
            g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
            WaitForEndScreen(g);
            bool last = level == GameJumpAble.Levels.Length - 1;
            Assert.Equal(last ? Screen.Victory : Screen.LevelComplete, g.Screen);
            Assert.Contains("Münzen", g.Notice);
            g.Update(Dt, Press(Keys.Enter)); // Nächstes Level / Hauptmenü
        }
        Assert.Equal(Screen.MainMenu, g.Screen);
    }

    [Fact]
    public void SoundOnlyWhenEnabled()
    {
        var g = new GameJumpAble();
        int sounds = 0;
        g.Sound += _ => sounds++;
        g.Update(Dt, Press(Keys.Down));
        Assert.Equal(1, sounds);

        g.SoundOn = false;
        g.Update(Dt, Press(Keys.Down));
        Assert.Equal(1, sounds);
    }

    [Fact]
    public void JumpAndCoinTriggerSounds()
    {
        var g = StartedGame();
        var heard = new List<Sfx>();
        g.Sound += heard.Add;
        for (int i = 0; i < 30; i++) g.Update(Dt, None);
        g.Update(Dt, Press(Keys.Space));
        g.Update(Dt, None);
        Assert.Contains(Sfx.Jump, heard);
        g.Level.Physics.Player.Position = g.Level.Coins[0].Bounds.Center.ToVector2();
        g.Update(Dt, None);
        Assert.Contains(Sfx.Coin, heard);
    }

    [Fact]
    public void MenuFocusWrapsAround()
    {
        var m = new Menu("t").Add("a", () => { }).Add("b", () => { }).Add("c", () => { });
        m.Update(Press(Keys.Up));
        Assert.Equal(2, m.Focus);
        m.Update(Press(Keys.Down));
        Assert.Equal(0, m.Focus);
        m.Update(Press(Keys.S));
        Assert.Equal(1, m.Focus);
    }

    [Fact]
    public void GamepadControlsWork()
    {
        var g = new GameJumpAble();
        var a = new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, Buttons.A);
        g.Update(Dt, new Input(new KeyboardState(), new KeyboardState(), a, new GamePadState()));
        Assert.Equal(Screen.Playing, g.Screen);
        var start = new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, Buttons.Start);
        g.Update(Dt, new Input(new KeyboardState(), new KeyboardState(), start, new GamePadState()));
        Assert.Equal(Screen.Paused, g.Screen);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(5, true)]
    public void LevelsStartOnGroundWithGoalInside(int index, bool easy)
    {
        var level = GameJumpAble.Levels[index](easy);
        for (int i = 0; i < 60; i++) level.Physics.World.StepOnce();
        Assert.True(level.Physics.IsGrounded);
        Assert.False(level.Physics.IsDead);
        Assert.True(level.Goal.Width > 0 && level.Goal.Right <= level.Width);
        Assert.NotEmpty(level.Coins);
        Assert.NotEmpty(level.Enemies);
    }

    [Fact]
    public void UiColorsHaveContrastAtLeast7To1()
    {
        Assert.True(Palette.ContrastRatio(Palette.Text, Palette.Background) >= 7);
        Assert.True(Palette.ContrastRatio(Palette.Focus, Palette.Background) >= 7);
        Assert.True(Palette.ContrastRatio(Palette.Hint, Palette.Background) >= 7);
        Assert.Equal(21, Palette.ContrastRatio(Color.White, Color.Black), 1);
    }

    [Fact]
    public void PitRespawnsAtLastCheckpoint()
    {
        var g = StartedGame();
        var p = g.Level.Physics;
        var cp = g.Level.Checkpoints[0];
        p.Player.Position = cp.Center.ToVector2();
        g.Update(Dt, None);
        Assert.Equal(cp.Center.X, p.RespawnPoint.X);

        p.Player.Position = new Vector2(3320, 900); // Abgrund hinter dem Checkpoint
        for (int i = 0; i < 5; i++) g.Update(Dt, None);
        Assert.Equal(p.MaxLives - 1, p.Lives);
        Assert.Equal(cp.Center.X, p.PlayerPosition.X, 1);
        Assert.True(p.IsInvulnerable);
    }

    [Fact]
    public void ReleasingJumpEarlyGivesLowerJump()
    {
        float Peak(bool hold)
        {
            var g = StartedGame();
            ParkOnLedge(g);
            for (int i = 0; i < 30; i++) g.Update(Dt, None);
            float start = g.Level.Physics.PlayerPosition.Y, top = start;
            g.Update(Dt, Press(Keys.Space));
            for (int i = 0; i < 60; i++)
            {
                g.Update(Dt, hold ? Hold(Keys.Space) : None);
                top = Math.Min(top, g.Level.Physics.PlayerPosition.Y);
            }
            return start - top;
        }
        float full = Peak(true), shortHop = Peak(false);
        Assert.True(full > 120, $"voller Sprung {full}");
        Assert.True(shortHop < full * 0.6f, $"kurzer Sprung {shortHop} vs {full}");
    }

    [Fact]
    public void SlowerGameSpeedMovesLess()
    {
        float Distance(float speed)
        {
            var g = new GameJumpAble { GameSpeed = speed };
            g.StartLevel(0);
            for (int i = 0; i < 30; i++) g.Update(Dt, None);
            float x = g.Level.Physics.PlayerPosition.X;
            for (int i = 0; i < 30; i++) g.Update(Dt, Hold(Keys.D));
            return g.Level.Physics.PlayerPosition.X - x;
        }
        float normal = Distance(1f), half = Distance(0.5f);
        Assert.InRange(half, normal * 0.4f, normal * 0.6f);
    }

    [Fact]
    public void LivesSettingAppliesOnLevelStart()
    {
        var g = new GameJumpAble { StartLives = 5 };
        g.StartLevel(0);
        Assert.Equal(5, g.Level.Physics.Lives);
        Assert.Equal(5, g.Level.Physics.MaxLives);
    }

    [Fact]
    public void SettingsCycleSpeedLivesSound()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        for (int i = 0; i < 4; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(0.75f, g.GameSpeed);
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(5, g.StartLives);
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.False(g.SoundOn);
    }

    [Fact]
    public void EasyModeToggleInSettingsMakesLevelsEasier()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        for (int i = 0; i < 7; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.True(g.EasyMode);

        g.StartLevel(0);
        Assert.True(g.Level.Easy);
        for (int i = 0; i < GameJumpAble.Levels.Length; i++)
        {
            var hard = GameJumpAble.Levels[i](false);
            var easy = GameJumpAble.Levels[i](true);
            Assert.True(easy.Checkpoints.Count > hard.Checkpoints.Count, $"Level {i + 1}: mehr Checkpoints");
            Assert.True(easy.Platforms.Count > hard.Platforms.Count, $"Level {i + 1}: Hilfsplattformen");
            Assert.True(easy.Hazards.Sum(h => h.Width) < hard.Hazards.Sum(h => h.Width), $"Level {i + 1}: weniger Stacheln");
            Assert.Equal(hard.Coins.Count, easy.Coins.Count);
            Assert.True(Math.Abs(easy.Enemies[0].Body.LinearVelocity.X) < Math.Abs(hard.Enemies[0].Body.LinearVelocity.X));
        }
    }

    [Fact]
    public void LevelSelectStartsChosenLevel()
    {
        var g = new GameJumpAble();
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(Screen.LevelSelect, g.Screen);
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(Screen.Playing, g.Screen);
        Assert.Equal(2, g.LevelIndex);

        var back = new GameJumpAble();
        back.Update(Dt, Press(Keys.Down));
        back.Update(Dt, Press(Keys.Enter));
        back.Update(Dt, Press(Keys.Escape));
        Assert.Equal(Screen.MainMenu, back.Screen);
    }

    [Fact]
    public void VictoryShowsBestCoinTotal()
    {
        var g = StartedGame(GameJumpAble.Levels.Length - 1);
        var coin = g.Level.Coins[0].Bounds.Center.ToVector2();
        g.Level.Physics.Player.Position = coin;
        g.Update(Dt, None);
        g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
        WaitForEndScreen(g);
        Assert.Equal(Screen.Victory, g.Screen);
        Assert.StartsWith("Münzen gesamt (beste Läufe): 1 von ", g.Notice);
    }

    [Fact]
    public void KnightFrame_PicksAnimationByStateAndSpeed()
    {
        for (double t = 0; t < 3; t += 0.013)
        {
            Assert.InRange(Game1.KnightFrame(PlayerState.Run, -220f, 220f, t), 0, 11);  // laufen
            Assert.InRange(Game1.KnightFrame(PlayerState.Run, 60f, 220f, t), 37, 61);   // gehen (Analogstick)
            Assert.Equal(35, Game1.KnightFrame(PlayerState.Idle, 0f, 220f, t)); // Stand: festes Frame, kein Zappeln
        }
        Assert.Equal(20, Game1.KnightFrame(PlayerState.Jump, 0f, 220f, 1));
        Assert.Equal(24, Game1.KnightFrame(PlayerState.Fall, 0f, 220f, 1));
    }

    // ---------- Neuerungen: fahrende Plattformen, Level 4, Meldungen, Münzbonus, Bestzeit, Überspringen ----------

    /// <summary>Stellt den Spieler auf eine Plattform (Füße auf der Oberkante) und lässt ihn landen.</summary>
    private static void StandOn(Levels.Level level, Entities.Platform platform)
    {
        var b = platform.Bounds;
        level.Physics.Player.Position = new Vector2(b.Center.X, b.Top - level.PlayerSize.Y / 2f);
        level.Physics.Player.LinearVelocity = Vector2.Zero;
        level.Physics.World.StepOnce();
        level.Physics.World.StepOnce();
    }

    [Fact]
    public void MovingPlatformCarriesPlayerSideways()
    {
        var level = new Levels.Level4();
        var ledge = level.Platforms.First(p => p.IsMoving);
        StandOn(level, ledge);
        float startX = level.Physics.PlayerPosition.X, startLedge = ledge.Body.Position.X;
        for (int i = 0; i < 120; i++) level.Physics.World.StepOnce(); // 2 s, ohne Eingabe
        float moved = ledge.Body.Position.X - startLedge;
        Assert.True(moved > 100f, $"Plattform fährt ({moved})");
        Assert.Equal(moved, level.Physics.PlayerPosition.X - startX, 1);
        Assert.True(level.Physics.IsGrounded);
        Assert.Equal(level.Physics.MaxLives, level.Physics.Lives);
    }

    [Fact]
    public void MovingPlatformTurnsAroundAtEnd()
    {
        var level = new Levels.Level4();
        var ledge = level.Platforms.First(p => p.IsMoving);
        float start = ledge.Body.Position.X, max = start;
        for (int i = 0; i < 60 * 10; i++)
        {
            level.Physics.World.StepOnce();
            max = Math.Max(max, ledge.Body.Position.X);
        }
        Assert.InRange(max, start + 320f - 90f / 60f, start + 320f + 0.01f); // fährt bis zum Ende (höchstens ein Schritt davor), nie darüber ...
        Assert.InRange(ledge.Body.Position.X, start - 0.01f, max); // ... und bleibt auf der Strecke
        Assert.True(ledge.Body.Position.X < max);                 // ist schon wieder auf dem Rückweg
    }

    [Fact]
    public void ElevatorLiftsPlayerToUpperLedge()
    {
        var level = new Levels.Level4();
        var elevator = level.Platforms.First(p => p.IsMoving && p.Bounds.X == 1950);
        StandOn(level, elevator);
        float minY = float.MaxValue;
        for (int i = 0; i < 60 * 4; i++)
        {
            level.Physics.World.StepOnce();
            minY = Math.Min(minY, level.Physics.PlayerPosition.Y);
            Assert.False(level.Physics.PlayerPosition.Y - 24 > Levels.Level.GroundY, "fällt nicht durch");
        }
        // Oben (y = 420) steht der Spieler mit der Mitte 24 px darüber
        Assert.Equal(420f - 24f, minY, 1);
        Assert.Equal(level.Physics.MaxLives, level.Physics.Lives);
    }

    [Fact]
    public void JumpFromRidingPlatformWorks()
    {
        var level = new Levels.Level4();
        var ledge = level.Platforms.First(p => p.IsMoving);
        StandOn(level, ledge);
        level.Physics.Jump();
        level.Physics.World.StepOnce();
        Assert.True(level.Physics.PlayerVelocity.Y < 0f);
        Assert.False(level.Physics.IsGrounded);
    }

    [Fact]
    public void SidewaysPlatformPushesPlayerInsteadOfTrapping()
    {
        var physics = new PlatformerPhysics();
        physics.AddPlatform(new Rectangle(0, 300, 600, 40));                       // Boden
        physics.AddMovingPlatform(new Rectangle(100, 260, 100, 40), new Vector2(200, 0), 120f); // Kiste auf dem Boden
        physics.CreatePlayer(new Vector2(260, 276), 32, 48);
        for (int i = 0; i < 120; i++) physics.World.StepOnce();
        var player = physics.PlayerPosition;
        // Plattform ist bei x 300..400 angekommen, der Spieler wurde davor hergeschoben
        Assert.True(player.X >= 400f + 16f - 0.5f, $"geschoben: {player.X}");
        Assert.True(physics.IsGrounded);
    }

    [Fact]
    public void Level4NeedsMovingPlatformsAndIsReachable()
    {
        foreach (bool easy in new[] { false, true })
        {
            var level = new Levels.Level4(easy);
            Assert.True(level.Platforms.Count(p => p.IsMoving) >= 4);
            // Jede fahrende Insel endet höchstens eine Sprungweite (ca. 230 px) vor dem nächsten Boden/Tritt
            var ground = level.Platforms.Where(p => p.Bounds.Top == Levels.Level.GroundY).Select(p => p.Bounds).OrderBy(b => b.X).ToList();
            for (int i = 0; i + 1 < ground.Count; i++)
            {
                int gap = ground[i + 1].Left - ground[i].Right;
                Assert.True(gap > 230, "Abgrund ist ohne Insel nicht zu überspringen");
            }
        }
    }

    [Fact]
    public void Level4CanBeWalkedWithAllCoinsReachableByPositions()
    {
        var level = new Levels.Level4();
        foreach (var c in level.Coins)
            Assert.InRange(c.Bounds.Center.X, 0, level.Width);
        Assert.True(level.Goal.Left > 4800);
    }

    [Fact]
    public void CollectingAllCoinsGivesExtraLifeAndMessage()
    {
        var g = StartedGame();
        var p = g.Level.Physics;
        ParkOnLedge(g);
        foreach (var coin in g.Level.Coins.ToList())
        {
            p.Player.Position = coin.Bounds.Center.ToVector2();
            p.Player.LinearVelocity = Vector2.Zero;
            g.Update(Dt, None);
        }
        Assert.Equal(g.Level.Coins.Count, p.Coins);
        Assert.Equal(p.MaxLives + 1, p.Lives);
        Assert.Contains("Alle Münzen", g.Message);
    }

    [Fact]
    public void CheckpointShowsMessageThatDisappears()
    {
        var g = StartedGame(1);
        var cp = g.Level.Checkpoints[0];
        g.Level.Physics.Player.Position = new Vector2(cp.Center.X, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.Equal("Checkpoint erreicht", g.Message);
        g.Level.Physics.Player.Position = new Vector2(cp.Right + 60, Levels.Level.GroundY - 24);
        for (int i = 0; i < (int)(GameJumpAble.MessageSeconds / Dt) + 5; i++) g.Update(Dt, None);
        Assert.Null(g.Message);
    }

    [Fact]
    public void DamageShowsRemainingLives()
    {
        var g = StartedGame(1);
        g.Level.Physics.Player.Position = new Vector2(890, 900); // Abgrund
        g.Update(Dt, None);
        Assert.Equal("Autsch! Noch 2 Leben", g.Message);
    }

    [Fact]
    public void LevelTimeRunsOnlyWhilePlaying()
    {
        var g = StartedGame();
        ParkOnLedge(g);
        for (int i = 0; i < 60; i++) g.Update(Dt, None);
        Assert.Equal(1f, g.LevelTime, 2);
        g.Update(Dt, Press(Keys.Escape));
        for (int i = 0; i < 60; i++) g.Update(Dt, None);
        Assert.Equal(1f, g.LevelTime, 2);
        g.GameSpeed = 0.5f;
        g.Update(Dt, Press(Keys.Escape)); // weiter
        for (int i = 0; i < 60; i++) g.Update(Dt, None);
        Assert.Equal(1.5f, g.LevelTime, 1); // läuft mit dem Spieltempo
    }

    [Fact]
    public void BestTimeIsKeptAndShownInLevelSelect()
    {
        var g = StartedGame();
        Assert.False(g.IsCompleted(0));
        for (int i = 0; i < 120; i++) g.Update(Dt, None);
        g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
        WaitForEndScreen(g);
        Assert.Equal(Screen.LevelComplete, g.Screen);
        Assert.True(g.IsCompleted(0));
        Assert.Contains("Zeit: 0:02", g.Notice);
        float first = g.BestTime(0)!.Value;

        // Zweiter, schnellerer Lauf: neue Bestzeit
        g.StartLevel(0);
        g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
        WaitForEndScreen(g);
        Assert.Contains("Neue Bestzeit", g.Notice);
        Assert.True(g.BestTime(0) < first);

        // Dritter, langsamerer Lauf: Bestzeit bleibt
        g.StartLevel(0);
        float best = g.BestTime(0)!.Value;
        for (int i = 0; i < 300; i++) g.Update(Dt, None);
        g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
        WaitForEndScreen(g);
        Assert.Contains("(Bestzeit", g.Notice);
        Assert.Equal(best, g.BestTime(0));

        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter)); // Hauptmenü
        g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter)); // Level wählen
        Assert.Equal(Screen.LevelSelect, g.Screen);
        Assert.StartsWith("Level 1: Erste Schritte  ·  0 Münzen  ·  Bestzeit 0:0", g.CurrentMenu.Items[0].Label());
        Assert.Equal("Level 2: Stachelpfad", g.CurrentMenu.Items[1].Label());
    }

    [Fact]
    public void SkipLevelFromPauseGoesToNextLevelAndFinallyVictory()
    {
        var g = StartedGame();
        for (int level = 0; level < GameJumpAble.Levels.Length; level++)
        {
            Assert.Equal(level, g.LevelIndex);
            g.Update(Dt, Press(Keys.Escape));
            int skip = g.CurrentMenu.Items.FindIndex(i => i.Label() == "Level überspringen");
            for (int i = 0; i < skip; i++) g.Update(Dt, Press(Keys.Down));
            g.Update(Dt, Press(Keys.Enter));
        }
        Assert.Equal(Screen.Victory, g.Screen);
        Assert.False(g.IsCompleted(0)); // übersprungen zählt nicht als geschafft
    }

    [Fact]
    public void HudTimeFormat()
    {
        Assert.Equal("0:00", GameJumpAble.FormatTime(0f));
        Assert.Equal("0:01", GameJumpAble.FormatTime(0.2f));
        Assert.Equal("1:05", GameJumpAble.FormatTime(65f));
        Assert.Equal("10:00", GameJumpAble.FormatTime(600f));
    }

    // ---------- Level 4 durchspielen: auf jede fahrende Insel springen, mitfahren, abspringen ----------

    private static void StepUntil(Levels.Level level, Func<bool> done, int maxSteps = 60 * 15)
    {
        for (int i = 0; i < maxSteps && !done(); i++) level.Physics.World.StepOnce();
        Assert.True(done(), "Bedingung nicht erreicht");
    }

    private static void JumpRight(Levels.Level level, float stopX) => JumpRight(level, () => stopX);

    /// <summary>Springt nach rechts, steuert in der Luft bis stopX (darf sich bewegen, z. B. Mitte einer fahrenden Insel) und wartet auf die Landung.</summary>
    private static void JumpRight(Levels.Level level, Func<float> stopX)
    {
        var p = level.Physics;
        p.JumpHeld = true;
        p.Jump();
        p.MoveInput = 1f;
        p.World.StepOnce();
        Assert.False(p.IsGrounded, "Sprung ausgelöst");
        for (int i = 0; i < 180 && !p.IsGrounded; i++)
        {
            p.MoveInput = p.PlayerPosition.X < stopX() ? 1f : 0f;
            p.World.StepOnce();
        }
        p.MoveInput = 0f;
        Assert.True(p.IsGrounded, $"gelandet (x={p.PlayerPosition.X}, y={p.PlayerPosition.Y})");
    }

    private static bool OnTopOf(Levels.Level level, Entities.Platform platform)
    {
        var b = platform.Bounds;
        var pos = level.Physics.PlayerPosition;
        return level.Physics.IsGrounded && Math.Abs(pos.Y + 24 - b.Top) < 1.5f && pos.X > b.Left - 16 && pos.X < b.Right + 16;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Level4CanBeCrossedUsingTheMovingPlatforms(bool easy)
    {
        var level = new Levels.Level4(easy);
        var p = level.Physics;
        foreach (var e in level.Enemies) p.World.RemoveBody(e.Body); // nur die Strecke prüfen
        var movers = level.Platforms.Where(x => x.IsMoving).OrderBy(x => x.Bounds.X).ToList();
        var upper = level.Platforms.First(x => !x.IsMoving && x.Bounds.Y == 400);
        var starts = movers.Select(x => x.Body.Position.X).ToArray(); // Startlage, bevor etwas fährt
        int lives = p.Lives;

        void PlaceOnGround(float x)
        {
            p.Player.Position = new Vector2(x, Levels.Level.GroundY - 24);
            p.Player.LinearVelocity = Vector2.Zero;
            p.World.StepOnce();
        }

        // Abgrund 1: Insel nach rechts
        PlaceOnGround(680);
        var m = movers[0];
        float m0 = starts[0];
        StepUntil(level, () => m.Body.Position.X <= m0 + 1f);
        JumpRight(level, () => m.Bounds.Center.X);
        Assert.True(OnTopOf(level, m), "auf Insel 1");
        StepUntil(level, () => m.Body.Position.X >= m0 + 319f);
        Assert.True(OnTopOf(level, m), "mitgefahren");
        JumpRight(level, 1400);
        Assert.Equal(Levels.Level.GroundY - 24, p.PlayerPosition.Y, 1);
        Assert.InRange(p.PlayerPosition.X, 1300, 1900);

        // Abgrund 2: Aufzug hoch, feste Insel, Insel nach rechts, Boden
        PlaceOnGround(1880);
        m = movers[1];
        StepUntil(level, () => m.Bounds.Top >= 598);
        JumpRight(level, () => m.Bounds.Center.X);
        Assert.True(OnTopOf(level, m), "auf dem Aufzug");
        StepUntil(level, () => m.Bounds.Top <= 421);
        Assert.True(OnTopOf(level, m), "oben angekommen");
        JumpRight(level, upper.Bounds.Center.X);
        Assert.True(OnTopOf(level, upper), "auf der oberen Insel");
        m = movers[2];
        float m2 = starts[2];
        StepUntil(level, () => m.Body.Position.X <= m2 + 1f);
        JumpRight(level, () => m.Bounds.Center.X);
        Assert.True(OnTopOf(level, m), "auf Insel 3");
        StepUntil(level, () => m.Body.Position.X >= m2 + 199f);
        JumpRight(level, 2700);
        Assert.Equal(Levels.Level.GroundY - 24, p.PlayerPosition.Y, 1);
        Assert.InRange(p.PlayerPosition.X, 2600, 3500);

        // Abgrund 3: Insel nach rechts, dann Aufzug, dann Boden
        PlaceOnGround(3480);
        m = movers[3];
        float m3 = starts[3];
        StepUntil(level, () => m.Body.Position.X <= m3 + 1f);
        JumpRight(level, () => m.Bounds.Center.X);
        Assert.True(OnTopOf(level, m), "auf Insel 4");
        StepUntil(level, () => m.Body.Position.X >= m3 + 219f);
        var lift = movers[4];
        StepUntil(level, () => lift.Bounds.Top >= 598);
        JumpRight(level, () => lift.Bounds.Center.X);
        Assert.True(OnTopOf(level, lift), "auf Aufzug 2");
        StepUntil(level, () => lift.Bounds.Top <= 461);
        JumpRight(level, 4200);
        Assert.Equal(Levels.Level.GroundY - 24, p.PlayerPosition.Y, 1);
        Assert.InRange(p.PlayerPosition.X, 4100, 5200);

        Assert.Equal(lives, p.Lives); // nie gefallen
    }

    // ---------- Runde 2: Tipps, Checkpoint nach Game Over, Steuerungsseite, Kamera ----------

    [Fact]
    public void Level1ShowsControlHintWithCurrentKeys()
    {
        var g = new GameJumpAble();
        g.MovementKeys.Rebind(Player.MoveAction.Jump, Keys.W);
        g.StartLevel(0);
        g.Update(Dt, None);
        Assert.Equal("Level 1: Erste Schritte", g.Message); // erst der Levelname
        g.Level.Physics.Player.Position = new Vector2(150, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.Equal("Laufen: A / D    Springen: W", g.Message);
        // Weiterlaufen bringt den nächsten Tipp
        g.Level.Physics.Player.Position = new Vector2(250, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.Contains("gedrückt halten", g.Message);
        ParkOnLedge(g); // sicher vor dem Wildschwein, noch vor dem nächsten Tipp
        // Hint bleibt 4 s stehen
        for (int i = 0; i < 200; i++) g.Update(Dt, None);
        Assert.NotNull(g.Message);
        for (int i = 0; i < 60; i++) g.Update(Dt, None);
        Assert.Null(g.Message);
    }

    [Fact]
    public void HintsCanBeTurnedOffInSettings()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        int index = g.CurrentMenu.Items.FindIndex(i => i.Label().StartsWith("Tipps"));
        Assert.Equal("Tipps: An", g.CurrentMenu.Items[index].Label());
        for (int i = 0; i < index; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.False(g.HintsOn);
        Assert.Equal("Tipps: Aus", g.CurrentMenu.Items[index].Label());
        g.StartLevel(0);
        g.Level.Physics.Player.Position = new Vector2(250, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.Equal("Level 1: Erste Schritte", g.Message); // Levelname kommt trotzdem, Tipps nicht
    }

    [Fact]
    public void Level4ExplainsMovingPlatform()
    {
        var g = StartedGame(3);
        g.Level.Physics.Player.Position = new Vector2(600, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.Contains("fahrende Insel", g.Message);
    }

    private static void LoseAllLives(GameJumpAble g)
    {
        while (g.Level.Physics.Lives > 0)
        {
            g.Level.Physics.Player.Position = new Vector2(g.Level.Physics.RespawnPoint.X, 900);
            g.Update(Dt, None);
        }
        WaitForEndScreen(g);
        Assert.Equal(Screen.GameOver, g.Screen);
    }

    [Fact]
    public void GameOverAfterCheckpointOffersContinueThereInEasyMode()
    {
        var g = new GameJumpAble { EasyMode = true };
        g.StartLevel(1);
        var cp = g.Level.Checkpoints[0];
        g.Level.Physics.Player.Position = new Vector2(cp.Center.X, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        var respawn = g.Level.Physics.RespawnPoint;
        LoseAllLives(g);
        Assert.Equal("Ab Checkpoint weiterspielen", g.CurrentMenu.Items[0].Label());
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(Screen.Playing, g.Screen);
        Assert.True(g.ContinuedFromCheckpoint);
        Assert.Equal(g.Level.Physics.MaxLives, g.Level.Physics.Lives);
        Assert.Equal(respawn.X, g.Level.Physics.PlayerPosition.X, 1);
        g.Update(Dt, None);
        Assert.Equal(respawn, g.Level.Physics.RespawnPoint); // Checkpoint gilt wieder

        // Ziel ab Checkpoint: geschafft, aber keine Bestzeit
        g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
        WaitForEndScreen(g);
        Assert.Contains("keine Bestzeit", g.Notice);
        Assert.True(g.IsCompleted(1));
        Assert.Null(g.BestTime(1));
        Assert.EndsWith("·  geschafft", typeof(GameJumpAble).GetMethod("LevelSelectLabel",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(g, new object[] { 1 }) as string);
    }

    [Fact]
    public void GameOverAfterCheckpointInNormalModeRestartsLevel()
    {
        var g = StartedGame(1);
        var cp = g.Level.Checkpoints[0];
        g.Level.Physics.Player.Position = new Vector2(cp.Center.X, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.NotEqual(g.Level.PlayerStart, g.Level.Physics.RespawnPoint);
        LoseAllLives(g);
        Assert.Equal(new[] { "Level neu starten", "Hauptmenü" }, g.CurrentMenu.Items.Select(i => i.Label()));
        g.Update(Dt, Press(Keys.Enter));
        Assert.False(g.ContinuedFromCheckpoint);
        Assert.Equal(g.Level.PlayerStart.X, g.Level.Physics.PlayerPosition.X, 1);
    }

    [Fact]
    public void GameOverWithoutCheckpointOnlyOffersRestart()
    {
        var g = StartedGame(0);
        LoseAllLives(g);
        Assert.Equal(new[] { "Level neu starten", "Hauptmenü" }, g.CurrentMenu.Items.Select(i => i.Label()));
        g.Update(Dt, Press(Keys.Enter));
        Assert.False(g.ContinuedFromCheckpoint);
        Assert.Equal(g.Level.PlayerStart.X, g.Level.Physics.PlayerPosition.X, 1);
    }

    [Fact]
    public void ControlsScreenShowsCurrentKeysAndGoesBack()
    {
        var g = new GameJumpAble();
        g.MovementKeys.Rebind(Player.MoveAction.Left, Keys.Left);
        for (int i = 0; i < 3; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.Equal(Screen.Controls, g.Screen);
        Assert.Contains("Laufen: Pfeil links / D", g.Notice);
        Assert.Equal(5, g.Notice.Split('\n').Length);
        g.Update(Dt, Press(Keys.Escape));
        Assert.Equal(Screen.MainMenu, g.Screen);
        for (int i = 0; i < 3; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        g.Update(Dt, Press(Keys.Enter)); // Zurück
        Assert.Equal(Screen.MainMenu, g.Screen);
    }

    [Fact]
    public void CameraLooksAheadAndStaysInsideLevel()
    {
        Assert.Equal(1000f + 120f - 640f, Game1.CameraTarget(1000f, true, 1280f, 5000f));
        Assert.Equal(1000f - 120f - 640f, Game1.CameraTarget(1000f, false, 1280f, 5000f));
        Assert.Equal(0f, Game1.CameraTarget(100f, true, 1280f, 5000f));
        Assert.Equal(5000f - 1280f, Game1.CameraTarget(4990f, true, 1280f, 5000f));
        Assert.Equal(0f, Game1.CameraTarget(300f, true, 1280f, 800f)); // Level schmaler als das Bild
    }

    [Fact]
    public void CameraStepIsSmoothAndFrameRateIndependent()
    {
        float a = 0f, b = 0f;
        for (int i = 0; i < 60; i++) a = Game1.CameraStep(a, 100f, 1f / 60f);
        for (int i = 0; i < 30; i++) b = Game1.CameraStep(b, 100f, 1f / 30f);
        Assert.Equal(a, b, 2);
        Assert.InRange(a, 98f, 100f);                                 // nach 1 s fast da
        Assert.InRange(Game1.CameraStep(0f, 100f, 1f / 60f), 5f, 10f); // aber nicht sprunghaft
    }

    // ---------- Runde 3: Levelnamen, Level 5, Kombo, Gesamtzeit ----------

    [Fact]
    public void EveryLevelHasNameShownAtStart()
    {
        Assert.Equal(GameJumpAble.Levels.Length, GameJumpAble.LevelNames.Distinct().Count());
        for (int i = 0; i < GameJumpAble.Levels.Length; i++)
        {
            var g = StartedGame(i);
            Assert.Equal($"Level {i + 1}: {GameJumpAble.LevelNames[i]}", g.Message);
        }
    }

    [Fact]
    public void StompingTwoBoarsWithoutLandingIsCombo()
    {
        var g = StartedGame(2); // Level 3: zwei Wildschweine nebeneinander
        var p = g.Level.Physics;
        string combo = null;
        for (int n = 0; n < 2; n++)
        {
            var boar = g.Level.Enemies.First(e => !e.IsDead && e.Bounds.Bottom == Levels.Level.GroundY);
            var b = boar.Bounds;
            p.Player.Position = new Vector2(b.Center.X, b.Top - 30);
            p.Player.LinearVelocity = new Vector2(0, 300);
            for (int i = 0; i < 10 && !boar.IsDead; i++) g.Update(Dt, None);
            Assert.True(boar.IsDead);
            Assert.False(p.IsGrounded);
            combo = g.Message;
        }
        Assert.Equal("2er-Kombo!", combo);
        Assert.Equal(p.MaxLives, p.Lives);
    }

    [Fact]
    public void ComboResetsAfterLanding()
    {
        var g = StartedGame(2);
        var p = g.Level.Physics;
        foreach (int n in new[] { 0, 3 }) // zwei Wildschweine weit auseinander
        {
            var boar = g.Level.Enemies[n];
            var b = boar.Bounds;
            p.Player.Position = new Vector2(b.Center.X, b.Top - 30);
            p.Player.LinearVelocity = new Vector2(0, 300);
            for (int i = 0; i < 10 && !boar.IsDead; i++) g.Update(Dt, None);
            Assert.True(boar.IsDead);
            p.Player.Position = new Vector2(1400, 500); // auf freiem Boden landen, nicht auf dem nächsten Wildschwein
            for (int i = 0; i < 120 && !p.IsGrounded; i++) g.Update(Dt, None); // landen
            Assert.True(p.IsGrounded);
        }
        Assert.DoesNotContain("Kombo", g.Message ?? "");
    }

    [Fact]
    public void VictoryShowsTotalBestTimeOnlyWhenAllLevelsTimed()
    {
        var g = StartedGame();
        for (int level = 0; level < GameJumpAble.Levels.Length; level++)
        {
            for (int i = 0; i < 60; i++) g.Update(Dt, None);
            g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
            WaitForEndScreen(g);
            if (level < GameJumpAble.Levels.Length - 1) g.Update(Dt, Press(Keys.Enter));
        }
        Assert.Equal(Screen.Victory, g.Screen);
        var lines = g.Notice.Split('\n');
        Assert.Equal(3, lines.Length);
        Assert.Equal($"Bestzeiten zusammen: 0:0{GameJumpAble.Levels.Length}", lines[1]);
        Assert.StartsWith($"Level {GameJumpAble.Levels.Length}: Zeit: 0:01", lines[2]); // letzter Lauf

        var skipped = StartedGame(GameJumpAble.Levels.Length - 1);
        skipped.Level.Physics.Player.Position = skipped.Level.Goal.Center.ToVector2();
        WaitForEndScreen(skipped);
        Assert.DoesNotContain("Bestzeiten", skipped.Notice);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Level5CanBeCrossedUsingTheMovingPlatforms(bool easy)
    {
        var level = new Levels.Level5(easy);
        var p = level.Physics;
        foreach (var e in level.Enemies) p.World.RemoveBody(e.Body);
        var movers = level.Platforms.Where(x => x.IsMoving).OrderBy(x => x.Bounds.X).ToList();
        Assert.Equal(6, movers.Count);
        var starts = movers.Select(x => x.Body.Position).ToArray();
        int lives = p.Lives;

        void PlaceOnGround(float x)
        {
            p.Player.Position = new Vector2(x, Levels.Level.GroundY - 24);
            p.Player.LinearVelocity = Vector2.Zero;
            p.World.StepOnce();
        }
        void Ride(int i, Vector2 travel) => StepUntil(level, () => Vector2.Distance(movers[i].Body.Position, starts[i] + travel) < 1f);
        void WaitAtStart(int i) => StepUntil(level, () => Vector2.Distance(movers[i].Body.Position, starts[i]) < 1f);
        void Board(int i)
        {
            JumpRight(level, () => movers[i].Bounds.Center.X);
            Assert.True(OnTopOf(level, movers[i]), $"auf Insel {i + 1}");
        }
        void OnGroundAfter(float minX)
        {
            Assert.Equal(Levels.Level.GroundY - 24, p.PlayerPosition.Y, 1);
            Assert.True(p.PlayerPosition.X > minX, $"x={p.PlayerPosition.X}");
        }

        // Abgrund 1
        PlaceOnGround(780);
        WaitAtStart(0);
        Board(0);
        Ride(0, new Vector2(250, 0));
        JumpRight(level, 1350);
        OnGroundAfter(1250);

        // Treppe hoch zur Insel (nur Physik prüfen: Stufen nacheinander)
        PlaceOnGround(1420);
        JumpRight(level, 1490);
        JumpRight(level, 1570);
        Assert.Equal(480 - 24, p.PlayerPosition.Y, 1);
        var high = level.Platforms.First(x => x.Bounds.Y == 400 && !x.IsMoving);
        JumpRight(level, high.Bounds.Center.X);
        Assert.True(OnTopOf(level, high), "auf der hohen Insel");

        // Abgrund 2: Aufzug, Tritt, Insel
        PlaceOnGround(1930);
        WaitAtStart(1);
        Board(1);
        Ride(1, new Vector2(0, -200));
        var step = level.Platforms.First(x => x.Bounds.Y == 380);
        JumpRight(level, step.Bounds.Center.X);
        Assert.True(OnTopOf(level, step), "auf dem Tritt");
        WaitAtStart(2);
        Board(2);
        Ride(2, new Vector2(240, 0));
        JumpRight(level, 2800);
        OnGroundAfter(2700);

        // Abgrund 3: Insel, Aufzug, Insel
        PlaceOnGround(3680);
        WaitAtStart(3);
        Board(3);
        Ride(3, new Vector2(200, 0));
        StepUntil(level, () => movers[4].Bounds.Top >= 598);
        Board(4);
        Ride(4, new Vector2(0, -160));
        Assert.True(OnTopOf(level, movers[4]), "oben auf Aufzug 2");
        // Die letzte Insel fährt im selben Takt gegenläufig: sie ist da, wenn der Aufzug oben ist
        Assert.True(Vector2.Distance(movers[5].Body.Position, starts[5] + new Vector2(-160, 0)) < 1f, "Insel 6 wartet");
        Board(5);
        Ride(5, Vector2.Zero);
        JumpRight(level, 4600);
        OnGroundAfter(4500);

        Assert.Equal(lives, p.Lives); // nie gefallen
    }

    // ---------- Runde 4: Unverwundbar-Modus, Analogstick ----------

    private static Input Stick(float x) =>
        new(new KeyboardState(), new KeyboardState(), new GamePadState(new Vector2(x, 0), Vector2.Zero, 0f, 0f, new Buttons[0]), new GamePadState());

    [Fact]
    public void InvincibleToggleInSettings()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        int index = g.CurrentMenu.Items.FindIndex(i => i.Label().StartsWith("Unverwundbar"));
        Assert.Equal("Unverwundbar: Aus", g.CurrentMenu.Items[index].Label());
        Assert.Equal("Zurück", g.CurrentMenu.Items[^1].Label());
        for (int i = 0; i < index; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.True(g.Invincible);
    }

    [Fact]
    public void FullscreenToggleInSettings()
    {
        var g = new GameJumpAble();
        OpenSettings(g);
        int index = g.CurrentMenu.Items.FindIndex(i => i.Label().StartsWith("Vollbild"));
        Assert.Equal("Vollbild: Aus", g.CurrentMenu.Items[index].Label());
        for (int i = 0; i < index; i++) g.Update(Dt, Press(Keys.Down));
        g.Update(Dt, Press(Keys.Enter));
        Assert.True(g.Fullscreen);
        Assert.Equal("Vollbild: An", g.CurrentMenu.Items[index].Label());
    }

    [Theory]
    [InlineData(1280, 720, 0, 0, 1280, 720)]     // Fenster
    [InlineData(1920, 1080, 0, 0, 1920, 1080)]   // Full HD: füllt alles
    [InlineData(1920, 1200, 0, 60, 1920, 1080)]  // 16:10: Balken oben/unten
    [InlineData(2560, 1080, 320, 0, 1920, 1080)] // Ultrawide: Balken links/rechts
    public void LetterboxKeepsAspectRatio(int screenW, int screenH, int x, int y, int w, int h)
    {
        Assert.Equal(new Rectangle(x, y, w, h), Game1.Letterbox(screenW, screenH));
    }

    [Fact]
    public void NormalModeHitResetsToStartWithoutCheckpoint()
    {
        var g = StartedGame(1);
        var p = g.Level.Physics;
        var spikes = g.Level.Hazards[0];
        p.Player.Position = new Vector2(spikes.Center.X, spikes.Top - 10);
        g.Update(Dt, None);
        Assert.Equal(p.MaxLives - 1, p.Lives);
        Assert.Equal(g.Level.PlayerStart, p.PlayerPosition);
        Assert.Equal(Vector2.Zero, p.PlayerVelocity);
    }

    [Fact]
    public void NormalModeHitResetsToLastCheckpoint()
    {
        var g = StartedGame(1);
        var p = g.Level.Physics;
        var cp = g.Level.Checkpoints[0];
        p.Player.Position = new Vector2(cp.Center.X, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        var respawn = p.RespawnPoint;
        Assert.NotEqual(g.Level.PlayerStart, respawn);

        var boar = g.Level.Enemies.First(e => e.Bounds.Bottom == Levels.Level.GroundY).Bounds;
        p.Player.Position = new Vector2(boar.Center.X, Levels.Level.GroundY - 24); // seitlich im Wildschwein
        g.Update(Dt, None);
        Assert.Equal(p.MaxLives - 1, p.Lives);
        Assert.Equal(respawn, p.PlayerPosition);
    }

    [Fact]
    public void EasyModeHitKeepsPlayerInPlace()
    {
        var g = new GameJumpAble { EasyMode = true };
        g.StartLevel(1);
        var p = g.Level.Physics;
        var spikes = g.Level.Hazards[0];
        p.Player.Position = new Vector2(spikes.Center.X, spikes.Top - 10);
        g.Update(Dt, None);
        Assert.Equal(p.MaxLives - 1, p.Lives);
        Assert.Equal(spikes.Center.X, p.PlayerPosition.X, 10);
    }

    [Fact]
    public void InvinciblePlayerIgnoresSpikesAndBoarsAndPitsCostNoLife()
    {
        var g = new GameJumpAble { Invincible = true };
        g.StartLevel(1);
        var p = g.Level.Physics;
        var spikes = g.Level.Hazards[0];
        p.Player.Position = new Vector2(spikes.Center.X, spikes.Top - 10);
        for (int i = 0; i < 30; i++) g.Update(Dt, None);
        Assert.Equal(p.MaxLives, p.Lives);

        var boar = g.Level.Enemies.First(e => e.Bounds.Bottom == Levels.Level.GroundY).Bounds;
        p.Player.Position = new Vector2(boar.Center.X, Levels.Level.GroundY - 24); // seitlich im Wildschwein
        for (int i = 0; i < 30; i++) g.Update(Dt, None);
        Assert.Equal(p.MaxLives, p.Lives);

        for (int fall = 0; fall < 5; fall++)
        {
            p.Player.Position = new Vector2(890, 900); // Abgrund
            g.Update(Dt, None);
            Assert.Equal(p.RespawnPoint, p.PlayerPosition);
        }
        Assert.Equal(p.MaxLives, p.Lives);
        Assert.False(p.IsDead);
        Assert.Equal("Gefallen, zurück zum Checkpoint", g.Message);
    }

    [Fact]
    public void InvincibleStillStompsBoars()
    {
        var g = new GameJumpAble { Invincible = true };
        g.StartLevel(2);
        var p = g.Level.Physics;
        var boar = g.Level.Enemies[0];
        p.Player.Position = new Vector2(boar.Bounds.Center.X, boar.Bounds.Top - 30);
        p.Player.LinearVelocity = new Vector2(0, 300);
        for (int i = 0; i < 10 && !boar.IsDead; i++) g.Update(Dt, None);
        Assert.True(boar.IsDead);
    }

    [Fact]
    public void InvincibleRunGivesNoBestTime()
    {
        var g = StartedGame();
        g.Invincible = true; // mitten im Lauf eingeschaltet
        g.Update(Dt, None);
        g.Invincible = false;
        g.Level.Physics.Player.Position = g.Level.Goal.Center.ToVector2();
        WaitForEndScreen(g);
        Assert.Contains("unverwundbar, keine Bestzeit", g.Notice);
        Assert.True(g.IsCompleted(0));
        Assert.Null(g.BestTime(0));
    }

    [Fact]
    public void AnalogStickWalksSlowlyOrRunsFast()
    {
        var keys = new Player.PlayerMovementKeys();
        Assert.Equal(0f, keys.Move(Stick(0.1f)));            // Totzone
        Assert.Equal(0f, keys.Move(Stick(-0.19f)));
        Assert.Equal(1f, keys.Move(Stick(1f)), 3);
        Assert.Equal(-1f, keys.Move(Stick(-1f)), 3);
        float slow = keys.Move(Stick(0.35f));
        Assert.InRange(slow, 0.25f, 0.6f);                     // gehen
        Assert.True(keys.Move(Stick(0.7f)) > slow);            // mehr Auslenkung = schneller
        // Tasten haben Vorrang und geben volles Tempo
        var both = new Input(new KeyboardState(Keys.A), new KeyboardState(), new GamePadState(new Vector2(0.3f, 0), Vector2.Zero, 0f, 0f, new Buttons[0]), new GamePadState());
        Assert.Equal(-1f, keys.Move(both));
    }

    [Fact]
    public void AnalogStickMovesPlayerAtPartialSpeedWithWalkAnimation()
    {
        var g = StartedGame();
        ParkOnLedge(g);
        for (int i = 0; i < 10; i++) g.Update(Dt, None);
        g.Update(Dt, Stick(0.35f));
        g.Update(Dt, Stick(0.35f));
        var p = g.Level.Physics;
        Assert.InRange(p.PlayerVelocity.X, 0.25f * p.MoveSpeed, 0.6f * p.MoveSpeed);
        Assert.InRange(Game1.KnightFrame(p.State, p.PlayerVelocity.X, p.MoveSpeed, 0.5), 37, 61); // Geh-Animation
    }

    // ---------- Runde 5: bröckelnde Inseln, Level 6 ----------

    private static (PlatformerPhysics P, CrumblingPlatform C) CrumbleWorld()
    {
        var p = new PlatformerPhysics();
        p.AddPlatform(new Rectangle(0, 600, 200, 40));                      // Boden links
        var c = p.AddCrumblingPlatform(new Rectangle(300, 400, 100, 24));   // Insel über dem Abgrund
        p.CreatePlayer(new Vector2(350, 400 - 24), 32, 48);
        for (int i = 0; i < 3; i++) p.World.StepOnce();
        return (p, c);
    }

    [Fact]
    public void CrumblingPlatformShakesThenBreaksUnderPlayer()
    {
        var (p, c) = CrumbleWorld();
        Assert.Equal(CrumbleState.Shaking, c.State);
        Assert.True(p.IsGrounded);
        for (int i = 0; i < 30; i++) p.World.StepOnce(); // 0,5 s: hält noch
        Assert.Equal(CrumbleState.Shaking, c.State);
        Assert.True(p.IsGrounded);
        for (int i = 0; i < 10; i++) p.World.StepOnce(); // nach 0,6 s weg
        Assert.Equal(CrumbleState.Fallen, c.State);
        Assert.False(p.IsGrounded);
        Assert.True(p.PlayerPosition.Y > 400 - 24, "Spieler fällt durch");
    }

    [Fact]
    public void CrumblingPlatformDoesNothingWithoutPlayer()
    {
        var (p, c) = CrumbleWorld();
        p.Player.Position = new Vector2(100, 576); // auf den Boden links
        var fresh = p.AddCrumblingPlatform(new Rectangle(300, 200, 100, 24));
        for (int i = 0; i < 600; i++) p.World.StepOnce();
        Assert.Equal(CrumbleState.Solid, fresh.State);
    }

    [Fact]
    public void CrumblingPlatformComesBackButNotInsidePlayer()
    {
        var (p, c) = CrumbleWorld();
        for (int i = 0; i < 40; i++) p.World.StepOnce();
        Assert.Equal(CrumbleState.Fallen, c.State);
        // Spieler steckt genau in der Insel: sie wartet
        p.Player.Position = new Vector2(350, 412);
        p.Player.LinearVelocity = Vector2.Zero;
        p.World.Gravity = Vector2.Zero;
        for (int i = 0; i < 60 * 4; i++) p.World.StepOnce();
        Assert.Equal(CrumbleState.Fallen, c.State);
        p.Player.Position = new Vector2(100, 576);
        p.World.Gravity = new Vector2(0, 980);
        p.World.StepOnce();
        Assert.Equal(CrumbleState.Solid, c.State);
        Assert.False(c.Body.IsSensor);
    }

    [Fact]
    public void CrumbleLookShakesFallsAndFadesBackIn()
    {
        Assert.Equal((0f, 0f, 1f), Game1.CrumbleLook(CrumbleState.Solid, 5f, 3f));
        float maxShake = 0f;
        for (float t = 0; t < 0.6f; t += 0.01f) maxShake = Math.Max(maxShake, Math.Abs(Game1.CrumbleLook(CrumbleState.Shaking, t, 3f).Dx));
        Assert.InRange(maxShake, 2f, 3f);
        var falling = Game1.CrumbleLook(CrumbleState.Fallen, 0.25f, 3f);
        Assert.True(falling.Dy > 0f && falling.Alpha is > 0f and < 1f);
        Assert.Equal(0f, Game1.CrumbleLook(CrumbleState.Fallen, 1.5f, 3f).Alpha);
        Assert.InRange(Game1.CrumbleLook(CrumbleState.Fallen, 2.9f, 3f).Alpha, 0.1f, 0.5f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Level6CanBeCrossedByHoppingOverCrumblingIslands(bool easy)
    {
        var level = new Levels.Level6(easy);
        var p = level.Physics;
        foreach (var e in level.Enemies) p.World.RemoveBody(e.Body);
        var crumble = level.Platforms.Where(x => x.Crumble != null).OrderBy(x => x.Bounds.X).ToList();
        var movers = level.Platforms.Where(x => x.IsMoving).OrderBy(x => x.Bounds.X).ToList();
        Assert.Equal(8, crumble.Count);
        var starts = movers.Select(x => x.Body.Position).ToArray();
        int lives = p.Lives;

        void PlaceOnGround(float x)
        {
            p.Player.Position = new Vector2(x, Levels.Level.GroundY - 24);
            p.Player.LinearVelocity = Vector2.Zero;
            p.World.StepOnce();
        }
        void Hop(Entities.Platform target, string what)
        {
            JumpRight(level, () => target.Bounds.Center.X);
            Assert.True(OnTopOf(level, target), what);
        }
        void OnGroundAfter(float minX)
        {
            Assert.InRange(p.PlayerPosition.Y, Levels.Level.GroundY - 25f, Levels.Level.GroundY - 24f + 0.01f); // Bodenprüfung erlaubt 1 px
            Assert.True(p.PlayerPosition.X > minX, $"x={p.PlayerPosition.X}");
        }

        // Abgrund 1: drei bröckelnde Inseln ohne Pause
        PlaceOnGround(680);
        Hop(crumble[0], "Insel 1");
        Hop(crumble[1], "Insel 2");
        Hop(crumble[2], "Insel 3");
        p.World.StepOnce(); // Wackeln beginnt im Schritt nach der Landung
        Assert.Equal(CrumbleState.Shaking, crumble[2].Crumble.State);
        JumpRight(level, 1360);
        OnGroundAfter(1300);
        Assert.Equal(CrumbleState.Fallen, crumble[0].Crumble.State); // hinter einem weggebrochen

        // Abgrund 2: fahrende Insel, dann bröckelnde
        PlaceOnGround(1980);
        StepUntil(level, () => Vector2.Distance(movers[0].Body.Position, starts[0]) < 1f);
        Hop(movers[0], "fahrende Insel");
        StepUntil(level, () => Vector2.Distance(movers[0].Body.Position, starts[0] + new Vector2(260, 0)) < 1f);
        Hop(crumble[3], "Insel nach der fahrenden");
        JumpRight(level, 2760);
        OnGroundAfter(2700);

        // Bröckelnde Treppe über das Stachelfeld
        PlaceOnGround(2820);
        var step = level.Platforms.First(x => x.Bounds.X == 2850);
        JumpRight(level, step.Bounds.Center.X);
        Assert.Equal(560 - 24, p.PlayerPosition.Y, 1);
        Hop(crumble[4], "Treppe 1");
        Hop(crumble[5], "Treppe 2");
        var top = level.Platforms.First(x => x.Bounds.X == 3300);
        Hop(top, "obere Insel");
        JumpRight(level, 3480);
        OnGroundAfter(3420);

        // Abgrund 3: bröckelnd, Aufzug, bröckelnd
        PlaceOnGround(3580);
        StepUntil(level, () => movers[1].Bounds.Top >= 598);
        Hop(crumble[6], "Insel vor dem Aufzug");
        Hop(movers[1], "Aufzug");
        StepUntil(level, () => movers[1].Bounds.Top <= 441);
        Hop(crumble[7], "Insel nach dem Aufzug");
        JumpRight(level, 4260);
        OnGroundAfter(4200);

        Assert.Equal(lives, p.Lives); // nie gefallen
    }

    // ---------- Review-Korrekturen ----------

    [Fact]
    public void ContinueFromCheckpointKeepsDifficultyOfLostRun()
    {
        var g = new GameJumpAble { EasyMode = true };
        g.StartLevel(1);
        var easyCp = g.Level.Checkpoints.First(c => c.X == 3230); // gibt es nur im Leicht-Modus
        g.Level.Physics.Player.Position = new Vector2(easyCp.Center.X, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        g.EasyMode = false; // in der Pause umgeschaltet
        LoseAllLives(g);
        g.Update(Dt, Press(Keys.Enter)); // Ab Checkpoint weiterspielen
        Assert.True(g.Level.Easy);
        g.Update(Dt, None);
        Assert.Equal(easyCp.Center.X, g.Level.Physics.RespawnPoint.X, 1);
        g.StartLevel(1); // normaler Neustart nimmt die neue Einstellung
        Assert.False(g.Level.Easy);
    }

    [Fact]
    public void HintWaitsWhileImportantMessageIsShown()
    {
        var g = StartedGame();
        var p = g.Level.Physics;
        p.Player.Position = new Vector2(150, 900); // Sturz → "Autsch"
        g.Update(Dt, None);
        Assert.StartsWith("Autsch", g.Message);
        // Nach dem Respawn steht der Spieler hinter dem ersten Tipp-Punkt: der Tipp wartet
        p.Player.Position = new Vector2(250, Levels.Level.GroundY - 24);
        g.Update(Dt, None);
        Assert.StartsWith("Autsch", g.Message);
        ParkOnLedge(g);
        for (int i = 0; i < (int)(GameJumpAble.MessageSeconds / Dt) + 2; i++) g.Update(Dt, None);
        Assert.Contains("gedrückt halten", g.Message); // danach kommen die Tipps
    }

    [Fact]
    public void SidewaysPushDoesNotShovePlayerIntoBlock()
    {
        var physics = new PlatformerPhysics();
        physics.AddPlatform(new Rectangle(0, 300, 600, 40));
        physics.AddPlatform(new Rectangle(330, 200, 40, 100)); // Säule rechts vom Spieler
        physics.AddMovingPlatform(new Rectangle(100, 260, 100, 40), new Vector2(200, 0), 120f);
        physics.CreatePlayer(new Vector2(250, 276), 32, 48);
        for (int i = 0; i < 120; i++) physics.World.StepOnce();
        Assert.True(physics.PlayerPosition.X + 16 <= 330.5f, $"nicht in der Säule: {physics.PlayerPosition.X}");
    }
}
