using System;
using JumpAbleMonoGame.Levels;
using JumpAbleMonoGame.Player;
using JumpAbleMonoGame.UI;
using Microsoft.Xna.Framework.Input;

namespace JumpAbleMonoGame;

public enum Screen { MainMenu, LevelSelect, Settings, Playing, Paused, GameOver, LevelComplete, Victory }

public enum Sfx { Menu, Jump, Coin, Hurt, Stomp, Goal, GameOver, Checkpoint }

/// <summary>
/// Spiellogik ohne Grafik: Bildschirme (Hauptmenü, Level, Pause, Einstellungen, Game Over, Levelende),
/// Levelwechsel, Zeitlimit, Pausenhinweis und Sound-Auslöser. <see cref="Game1"/> zeichnet nur.
/// Einstellungen leben nur im Speicher (Pflichtenheft 10.5).
/// </summary>
public class GameJumpAble
{
    /// <summary>Level-Fabriken, Parameter = Leicht-Modus.</summary>
    public static readonly Func<bool, Level>[] Levels = { e => new Level1(e), e => new Level2(e), e => new Level3(e) };
    public static readonly int[] TimeLimitOptions = { 60, 120, 180, 300 };
    public static readonly float[] GameSpeedOptions = { 1f, 0.75f, 0.5f };
    public static readonly int[] LivesOptions = { 3, 5, 9 };
    public const float BreakReminderSeconds = 30 * 60;
    /// <summary>So lange bleibt das Level nach Tod/Ziel noch sichtbar, bevor das Menü kommt.</summary>
    public const float EndDelaySeconds = 1f;

    // Einstellungen
    public PlayerMovementKeys MovementKeys { get; } = new();
    public bool TimeLimitOn { get; set; }
    public int TimeLimitSeconds { get; set; } = 180;
    public bool SoundOn { get; set; } = true;
    /// <summary>Barrierefreiheit: langsameres Spiel (Physik und Zeitlimit laufen langsamer).</summary>
    public float GameSpeed { get; set; } = 1f;
    /// <summary>Leben pro Level, gilt ab dem nächsten Levelstart.</summary>
    public int StartLives { get; set; } = 3;
    /// <summary>Leicht-Modus: Hilfsplattformen, mehr Checkpoints, weniger Stacheln, langsamere Gegner. Gilt ab dem nächsten Levelstart.</summary>
    public bool EasyMode { get; set; }
    /// <summary>Wird von <see cref="Game1"/> angewendet.</summary>
    public bool Fullscreen { get; set; }

    // Zustand
    public Screen Screen { get; private set; } = Screen.MainMenu;
    public Level Level { get; private set; }
    public int LevelIndex { get; private set; }
    public float TimeLeft { get; private set; }
    /// <summary>Spielzeit seit dem letzten Pausenhinweis.</summary>
    public float PlayTime { get; private set; }
    /// <summary>Zusatzinfo zum aktuellen Bildschirm (Grund für Game Over, Pausenhinweis, Münzen).</summary>
    public string Notice { get; private set; }
    /// <summary>Wartet auf eine Taste für diese Aktion (Einstellungen → Taste umbelegen).</summary>
    public MoveAction? Rebinding { get; private set; }
    public bool ExitRequested { get; private set; }

    public event Action<Sfx> Sound;

    private readonly Menu _main, _levelSelect, _settings, _pause, _gameOver, _levelComplete, _victory;
    private Screen _settingsReturn;
    private float _endTimer;
    private readonly int[] _bestCoins = new int[Levels.Length];

    public Menu CurrentMenu => Screen switch
    {
        Screen.MainMenu => _main,
        Screen.LevelSelect => _levelSelect,
        Screen.Settings => _settings,
        Screen.Paused => _pause,
        Screen.GameOver => _gameOver,
        Screen.LevelComplete => _levelComplete,
        Screen.Victory => _victory,
        _ => null
    };

    public GameJumpAble()
    {
        _main = new Menu("JumpAble")
            .Add("Spielen", () => StartLevel(0))
            .Add("Level wählen", () => SetScreen(Screen.LevelSelect))
            .Add("Einstellungen", OpenSettings)
            .Add("Beenden", () => ExitRequested = true);

        _levelSelect = new Menu("Level wählen");
        for (int i = 0; i < Levels.Length; i++)
        {
            int index = i;
            _levelSelect.Add(() => $"Level {index + 1}" + (_bestCoins[index] > 0 ? $"  (Münzen: {_bestCoins[index]})" : ""),
                () => StartLevel(index));
        }
        _levelSelect.Add("Zurück", () => SetScreen(Screen.MainMenu));

        _settings = new Menu("Einstellungen")
            .Add(() => KeyLabel("Links", MoveAction.Left), () => Rebinding = MoveAction.Left)
            .Add(() => KeyLabel("Rechts", MoveAction.Right), () => Rebinding = MoveAction.Right)
            .Add(() => KeyLabel("Springen", MoveAction.Jump), () => Rebinding = MoveAction.Jump)
            .Add(() => "Zeitlimit: " + (TimeLimitOn ? $"{TimeLimitSeconds} Sekunden" : "Aus"), NextTimeLimit)
            .Add(() => $"Spieltempo: {GameSpeed * 100:0} %", () => GameSpeed = Next(GameSpeedOptions, GameSpeed))
            .Add(() => $"Leben: {StartLives}", () => StartLives = Next(LivesOptions, StartLives))
            .Add(() => "Sound: " + (SoundOn ? "An" : "Aus"), () => SoundOn = !SoundOn)
            .Add(() => "Vollbild: " + (Fullscreen ? "An" : "Aus"), () => Fullscreen = !Fullscreen)
            .Add(() => "Leicht-Modus: " + (EasyMode ? "An" : "Aus") + (Level != null && Level.Easy != EasyMode ? " (ab Levelstart)" : ""),
                () => EasyMode = !EasyMode)
            .Add("Zurück", () => SetScreen(_settingsReturn));

        _pause = new Menu("Pause")
            .Add("Weiterspielen", Resume)
            .Add("Level neu starten", () => StartLevel(LevelIndex))
            .Add("Einstellungen", OpenSettings)
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        _gameOver = new Menu("Game Over")
            .Add("Nochmal versuchen", () => StartLevel(LevelIndex))
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        _levelComplete = new Menu("Level geschafft!")
            .Add("Nächstes Level", () => StartLevel(LevelIndex + 1))
            .Add("Level wiederholen", () => StartLevel(LevelIndex))
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        _victory = new Menu("Alle Level geschafft!")
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        foreach (var m in new[] { _main, _levelSelect, _settings, _pause, _gameOver, _levelComplete, _victory })
            m.Navigated += () => Play(Sfx.Menu);
    }

    public void Update(float dt, Input input)
    {
        if (Rebinding is { } action)
        {
            if (input.Back) Rebinding = null;
            else if (input.FirstPressedKey() is { } key && MovementKeys.Rebind(action, key))
            {
                Rebinding = null;
                Play(Sfx.Menu);
            }
            return;
        }

        if (Screen == Screen.Playing)
        {
            UpdatePlaying(dt, input);
            return;
        }

        if (input.Back && Screen == Screen.Paused) Resume();
        else if (input.Back && Screen == Screen.Settings) SetScreen(_settingsReturn);
        else if (input.Back && Screen == Screen.LevelSelect) SetScreen(Screen.MainMenu);
        else CurrentMenu?.Update(input);
    }

    public void StartLevel(int index)
    {
        LevelIndex = index;
        Level = Levels[index](EasyMode);
        TimeLeft = TimeLimitSeconds;
        _endTimer = 0f;
        var p = Level.Physics;
        p.MaxLives = p.Lives = StartLives;
        p.Jumped += () => Play(Sfx.Jump);
        p.CoinCollected += _ => Play(Sfx.Coin);
        p.PlayerDamaged += lives => Play(lives > 0 ? Sfx.Hurt : Sfx.GameOver);
        p.EnemyKilled += _ => Play(Sfx.Stomp);
        p.LevelCompleted += () => Play(Sfx.Goal);
        p.CheckpointReached += () => Play(Sfx.Checkpoint);
        SetScreen(Screen.Playing);
    }

    public void Pause(string notice = null)
    {
        SetScreen(Screen.Paused);
        Notice = notice;
    }

    private void Resume() => SetScreen(Screen.Playing);

    private void UpdatePlaying(float dt, Input input)
    {
        if (input.Back)
        {
            Pause();
            return;
        }

        var p = Level.Physics;
        p.MoveInput = MovementKeys.Move(input);
        p.JumpHeld = MovementKeys.JumpHeld(input);
        if (MovementKeys.JumpPressed(input)) p.Jump();
        p.World.TimeScale = GameSpeed;
        p.World.Update(dt);

        // Nach Tod/Ziel das Level noch kurz zeigen, damit man sieht, was passiert ist.
        if (p.IsDead || p.IsLevelComplete)
        {
            _endTimer += dt;
            if (_endTimer < EndDelaySeconds) return;
            if (p.IsDead) EndScreen(Screen.GameOver, "Keine Leben mehr.");
            else CompleteLevel(p.Coins);
            return;
        }
        if (TimeLimitOn)
        {
            TimeLeft = Math.Max(0f, TimeLeft - dt * GameSpeed);
            if (TimeLeft == 0f)
            {
                Play(Sfx.GameOver);
                EndScreen(Screen.GameOver, "Die Zeit ist abgelaufen.");
                return;
            }
        }

        PlayTime += dt;
        if (PlayTime >= BreakReminderSeconds)
        {
            PlayTime = 0f;
            Pause("Du spielst seit 30 Minuten. Zeit für eine kurze Pause!");
        }
    }

    private void CompleteLevel(int coins)
    {
        _bestCoins[LevelIndex] = Math.Max(_bestCoins[LevelIndex], coins);
        if (LevelIndex < Levels.Length - 1)
        {
            EndScreen(Screen.LevelComplete, $"Münzen: {coins} von {Level.Coins.Count}");
            return;
        }
        int best = 0, total = 0;
        for (int i = 0; i < Levels.Length; i++)
        {
            best += _bestCoins[i];
            total += Levels[i](EasyMode).Coins.Count;
        }
        EndScreen(Screen.Victory, $"Münzen gesamt (beste Läufe): {best} von {total}");
    }

    private void EndScreen(Screen screen, string notice)
    {
        SetScreen(screen);
        Notice = notice;
    }

    private void OpenSettings()
    {
        _settingsReturn = Screen;
        SetScreen(Screen.Settings);
    }

    private void SetScreen(Screen screen)
    {
        Screen = screen;
        Notice = null;
        if (CurrentMenu != null) CurrentMenu.Focus = 0;
    }

    /// <summary>Aus → 60 → 120 → 180 → 300 → Aus.</summary>
    private void NextTimeLimit()
    {
        int i = Array.IndexOf(TimeLimitOptions, TimeLimitSeconds);
        if (!TimeLimitOn) (TimeLimitOn, TimeLimitSeconds) = (true, TimeLimitOptions[0]);
        else if (i == TimeLimitOptions.Length - 1) TimeLimitOn = false;
        else TimeLimitSeconds = TimeLimitOptions[i + 1];
    }

    private static T Next<T>(T[] options, T current) => options[(Array.IndexOf(options, current) + 1) % options.Length];

    private string KeyLabel(string name, MoveAction action) =>
        Rebinding == action ? $"{name}: Taste drücken (Esc: Abbrechen)" : $"{name}: {KeyName(MovementKeys[action])}";

    public static string KeyName(Keys key) => key switch
    {
        Keys.Space => "Leertaste",
        Keys.Left => "Pfeil links",
        Keys.Right => "Pfeil rechts",
        Keys.Up => "Pfeil hoch",
        Keys.Down => "Pfeil runter",
        _ => key.ToString()
    };

    private void Play(Sfx sfx)
    {
        if (SoundOn) Sound?.Invoke(sfx);
    }
}
