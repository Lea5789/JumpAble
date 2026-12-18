using System;
using JumpAbleMonoGame.Levels;
using JumpAbleMonoGame.Player;
using JumpAbleMonoGame.UI;
using Microsoft.Xna.Framework.Input;

namespace JumpAbleMonoGame;

public enum Screen { MainMenu, LevelSelect, Settings, Controls, Playing, Paused, GameOver, LevelComplete, Victory }

public enum Sfx { Menu, Jump, Coin, Hurt, Stomp, Goal, GameOver, Checkpoint }

/// <summary>
/// Spiellogik ohne Grafik: Bildschirme (Hauptmenü, Level, Pause, Einstellungen, Game Over, Levelende),
/// Levelwechsel, Zeitlimit, Pausenhinweis und Sound-Auslöser. <see cref="Game1"/> zeichnet nur.
/// Einstellungen leben nur im Speicher (Pflichtenheft 10.5).
/// </summary>
public class GameJumpAble
{
    /// <summary>Level-Fabriken, Parameter = Leicht-Modus.</summary>
    public static readonly Func<bool, Level>[] Levels = { e => new Level1(e), e => new Level2(e), e => new Level3(e), e => new Level4(e), e => new Level5(e), e => new Level6(e) };
    /// <summary>Levelnamen für die Auswahl, ohne jedes Level aufzubauen.</summary>
    public static readonly string[] LevelNames = Array.ConvertAll(Levels, f => f(false).Name);
    public static readonly int[] TimeLimitOptions = { 60, 120, 180, 300 };
    public static readonly float[] GameSpeedOptions = { 1f, 0.75f, 0.5f };
    public static readonly int[] LivesOptions = { 3, 5, 9 };
    public const float BreakReminderSeconds = 30 * 60;
    /// <summary>So lange bleibt das Level nach Tod/Ziel noch sichtbar, bevor das Menü kommt.</summary>
    public const float EndDelaySeconds = 1f;
    /// <summary>So lange steht eine Meldung (Checkpoint, Treffer, Bonus) im HUD.</summary>
    public const float MessageSeconds = 2.5f;
    /// <summary>Tipps bleiben länger stehen, damit man sie in Ruhe lesen kann.</summary>
    public const float HintSeconds = 4f;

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
    /// <summary>Vollbild: das Spiel füllt den ganzen Bildschirm (randloses Fenster, skaliert). Wird von <see cref="Game1"/> angewendet.</summary>
    public bool Fullscreen { get; set; }
    /// <summary>Tipps im Level anzeigen (z. B. Steuerung am Anfang von Level 1).</summary>
    public bool HintsOn { get; set; } = true;
    /// <summary>Hilfsmodus: kein Schaden durch Gegner/Stacheln, Stürze kosten kein Leben. Wirkt sofort, Lauf zählt dann nicht als Bestzeit.</summary>
    public bool Invincible { get; set; }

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
    /// <summary>Kurze Meldung im HUD, damit jeder Ton auch als Text sichtbar ist (z. B. "Checkpoint erreicht").</summary>
    public string Message { get; private set; }
    /// <summary>Restzeit der Meldung in Sekunden.</summary>
    public float MessageTime { get; private set; }
    /// <summary>Spielzeit im aktuellen Level (läuft mit dem Spieltempo, steht in der Pause).</summary>
    public float LevelTime { get; private set; }
    /// <summary>Lauf wurde am Checkpoint fortgesetzt: zählt nicht als Bestzeit.</summary>
    public bool ContinuedFromCheckpoint { get; private set; }
    /// <summary>In diesem Lauf war "Unverwundbar" an: zählt nicht als Bestzeit.</summary>
    public bool UsedInvincible { get; private set; }

    public event Action<Sfx> Sound;

    private readonly Menu _main, _levelSelect, _settings, _controls, _pause, _gameOver, _levelComplete, _victory;
    private int _nextHint;
    /// <summary>Gegner, die seit der letzten Landung besiegt wurden.</summary>
    private int _combo;
    private bool _messageImportant;
    /// <summary>Letzter erreichter Checkpoint beim Game Over, null = keiner.</summary>
    private Microsoft.Xna.Framework.Vector2? _gameOverCheckpoint;
    private Screen _settingsReturn;
    private float _endTimer;
    private readonly int[] _bestCoins = new int[Levels.Length];
    /// <summary>Beste Zeit je Level in Sekunden, null = noch nicht geschafft.</summary>
    private readonly float?[] _bestTimes = new float?[Levels.Length];

    private readonly bool[] _completed = new bool[Levels.Length];

    public bool IsCompleted(int level) => _completed[level];
    public float? BestTime(int level) => _bestTimes[level];

    public Menu CurrentMenu => Screen switch
    {
        Screen.MainMenu => _main,
        Screen.LevelSelect => _levelSelect,
        Screen.Settings => _settings,
        Screen.Controls => _controls,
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
            .Add("Steuerung", OpenControls)
            .Add("Beenden", () => ExitRequested = true);

        _controls = new Menu("Steuerung")
            .Add("Zurück", () => SetScreen(Screen.MainMenu));

        _levelSelect = new Menu("Level wählen");
        for (int i = 0; i < Levels.Length; i++)
        {
            int index = i;
            _levelSelect.Add(() => LevelSelectLabel(index), () => StartLevel(index));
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
            .Add(() => "Leicht-Modus: " + (EasyMode ? "An" : "Aus") + (Level != null && Level.Easy != EasyMode ? " (ab Levelstart)" : ""),
                () => EasyMode = !EasyMode)
            .Add(() => "Tipps: " + (HintsOn ? "An" : "Aus"), () => HintsOn = !HintsOn)
            .Add(() => "Unverwundbar: " + (Invincible ? "An" : "Aus"), () => Invincible = !Invincible)
            .Add(() => "Vollbild: " + (Fullscreen ? "An" : "Aus"), () => Fullscreen = !Fullscreen)
            .Add("Zurück", () => SetScreen(_settingsReturn));

        _pause = new Menu("Pause")
            .Add("Weiterspielen", Resume)
            .Add("Level neu starten", () => StartLevel(LevelIndex))
            .Add("Einstellungen", OpenSettings)
            .Add("Level überspringen", SkipLevel)
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        _gameOver = new Menu("Game Over"); // Einträge je nach Checkpoint, siehe GameOver()

        _levelComplete = new Menu("Level geschafft!")
            .Add("Nächstes Level", () => StartLevel(LevelIndex + 1))
            .Add("Level wiederholen", () => StartLevel(LevelIndex))
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        _victory = new Menu("Alle Level geschafft!")
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));

        foreach (var m in new[] { _main, _levelSelect, _settings, _controls, _pause, _gameOver, _levelComplete, _victory })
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
        else if (input.Back && Screen is Screen.LevelSelect or Screen.Controls) SetScreen(Screen.MainMenu);
        else CurrentMenu?.Update(input);
    }

    public void StartLevel(int index) => StartLevel(index, null, EasyMode);

    /// <summary>Startet ein Level neu, optional direkt an einem Checkpoint (nach Game Over).</summary>
    private void StartLevel(int index, Microsoft.Xna.Framework.Vector2? at, bool easy)
    {
        LevelIndex = index;
        ContinuedFromCheckpoint = at != null;
        UsedInvincible = Invincible;
        Level = Levels[index](easy);
        TimeLeft = TimeLimitSeconds;
        LevelTime = 0f;
        _endTimer = 0f;
        ShowMessage(null);
        var p = Level.Physics;
        p.MaxLives = p.Lives = StartLives;
        p.RespawnOnDamage = !easy; // normaler Modus: Treffer = zurück zum Checkpoint/Start
        p.Jumped += () => Play(Sfx.Jump);
        p.CoinCollected += coins =>
        {
            Play(Sfx.Coin);
            if (coins != Level.Coins.Count) return;
            p.Lives++; // Bonus für alle Münzen, darf über das Startmaximum gehen
            ShowMessage("Alle Münzen gesammelt! +1 Leben");
        };
        p.PlayerDamaged += lives =>
        {
            Play(lives > 0 ? Sfx.Hurt : Sfx.GameOver);
            ShowMessage(lives > 0 ? $"Autsch! Noch {lives} Leben" : "Keine Leben mehr");
        };
        _combo = 0;
        p.EnemyKilled += _ =>
        {
            Play(Sfx.Stomp);
            if (++_combo >= 2) ShowMessage($"{_combo}er-Kombo!");
        };
        p.LevelCompleted += () => Play(Sfx.Goal);
        p.CheckpointReached += () =>
        {
            Play(Sfx.Checkpoint);
            ShowMessage("Checkpoint erreicht");
        };
        p.Respawned += () =>
        {
            if (!p.Invincible) return; // sonst kam schon "Autsch! Noch x Leben"
            Play(Sfx.Hurt);
            ShowMessage("Gefallen, zurück zum Checkpoint");
        };
        if (at is { } pos) p.Player.Position = pos;
        else ShowMessage($"Level {index + 1}: {Level.Name}", important: false);
        // Tipps hinter dem Startpunkt überspringen
        _nextHint = 0;
        if (at != null)
            while (_nextHint < Level.Hints.Count && Level.Hints[_nextHint].X < p.PlayerPosition.X) _nextHint++;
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
        p.Invincible = Invincible;
        UsedInvincible |= Invincible;
        p.World.TimeScale = GameSpeed;
        p.World.Update(dt);
        if (p.IsGrounded) _combo = 0;
        MessageTime = Math.Max(0f, MessageTime - dt);
        if (MessageTime == 0f) (Message, _messageImportant) = (null, false);
        // Tipps warten, solange eine wichtige Meldung (Treffer, Bonus, Checkpoint) steht
        while (_nextHint < Level.Hints.Count && p.PlayerPosition.X >= Level.Hints[_nextHint].X && !(HintsOn && _messageImportant))
        {
            if (HintsOn) ShowMessage(FormatHint(Level.Hints[_nextHint].Text), HintSeconds, important: false);
            _nextHint++;
        }

        // Nach Tod/Ziel das Level noch kurz zeigen, damit man sieht, was passiert ist.
        if (p.IsDead || p.IsLevelComplete)
        {
            _endTimer += dt;
            if (_endTimer < EndDelaySeconds) return;
            if (p.IsDead) GameOver("Keine Leben mehr.");
            else CompleteLevel(p.Coins);
            return;
        }
        LevelTime += dt * GameSpeed;
        if (TimeLimitOn)
        {
            TimeLeft = Math.Max(0f, TimeLeft - dt * GameSpeed);
            if (TimeLeft == 0f)
            {
                Play(Sfx.GameOver);
                GameOver("Die Zeit ist abgelaufen.");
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
        _completed[LevelIndex] = true;
        float? best = _bestTimes[LevelIndex];
        string time = $"Zeit: {FormatTime(LevelTime)}";
        if (ContinuedFromCheckpoint || UsedInvincible)
        {
            time += ContinuedFromCheckpoint ? "  (ab Checkpoint, keine Bestzeit)" : "  (unverwundbar, keine Bestzeit)";
        }
        else if (best == null || LevelTime < best)
        {
            _bestTimes[LevelIndex] = LevelTime;
            if (best != null) time += "  Neue Bestzeit!";
        }
        else time += $"  (Bestzeit {FormatTime(best.Value)})";
        if (LevelIndex < Levels.Length - 1)
        {
            EndScreen(Screen.LevelComplete, $"Münzen: {coins} von {Level.Coins.Count}    {time}");
            return;
        }
        ShowVictory($"Level {LevelIndex + 1}: {time}");
    }

    /// <summary>Barrierefreiheit: wer an einem Level hängen bleibt, kann es aus dem Pausemenü überspringen.</summary>
    private void SkipLevel()
    {
        if (LevelIndex < Levels.Length - 1) StartLevel(LevelIndex + 1);
        else ShowVictory();
    }

    /// <param name="lastRun">Zeile zum gerade geschafften letzten Level, null beim Überspringen.</param>
    private void ShowVictory(string lastRun = null)
    {
        int best = 0, total = 0;
        for (int i = 0; i < Levels.Length; i++)
        {
            best += _bestCoins[i];
            total += Levels[i](EasyMode).Coins.Count;
        }
        string notice = $"Münzen gesamt (beste Läufe): {best} von {total}";
        // Gesamtzeit nur, wenn jedes Level mit Zeit geschafft wurde (nicht übersprungen, nicht ab Checkpoint)
        if (Array.TrueForAll(_bestTimes, t => t != null))
        {
            float sum = 0f;
            foreach (var t in _bestTimes) sum += t.Value;
            notice += $"\nBestzeiten zusammen: {FormatTime(sum)}";
        }
        if (lastRun != null) notice += "\n" + lastRun;
        EndScreen(Screen.Victory, notice);
    }

    /// <summary>Game Over: das Level beginnt von vorne. Nur im Leicht-Modus kann man mit erreichtem
    /// Checkpoint dort mit vollen Leben weiterspielen.</summary>
    private void GameOver(string reason)
    {
        var p = Level.Physics;
        _gameOverCheckpoint = Level.Easy && p.RespawnPoint != Level.PlayerStart ? p.RespawnPoint : null;
        _gameOver.Items.Clear();
        // Gleicher Schwierigkeitsgrad wie im verlorenen Lauf: nur dort gibt es diesen Checkpoint sicher
        bool easy = Level.Easy;
        if (_gameOverCheckpoint is { } cp) _gameOver.Add("Ab Checkpoint weiterspielen", () => StartLevel(LevelIndex, cp, easy));
        _gameOver.Add("Level neu starten", () => StartLevel(LevelIndex))
            .Add("Hauptmenü", () => SetScreen(Screen.MainMenu));
        EndScreen(Screen.GameOver, reason);
    }

    private string FormatHint(string text) => text
        .Replace("{left}", KeyName(MovementKeys[MoveAction.Left]))
        .Replace("{right}", KeyName(MovementKeys[MoveAction.Right]))
        .Replace("{jump}", KeyName(MovementKeys[MoveAction.Jump]));

    /// <summary>Text des Steuerungs-Bildschirms, mit der aktuellen Tastenbelegung. Zeilen durch \n getrennt.</summary>
    public string ControlsText => FormatHint(
        "Laufen: {left} / {right}  (Controller: Steuerkreuz oder linker Stick)\n" +
        "Springen: {jump}  (Controller: A), halten = höher\n" +
        "Pause: Esc  (Controller: Start)\n" +
        "Wildschweine: von oben draufspringen\n" +
        "Alle Münzen eines Levels: +1 Leben");

    /// <summary>m:ss, z. B. 1:05.</summary>
    public static string FormatTime(float seconds)
    {
        int s = (int)MathF.Ceiling(seconds);
        return $"{s / 60}:{s % 60:00}";
    }

    private string LevelSelectLabel(int i)
    {
        string label = $"Level {i + 1}: {LevelNames[i]}";
        if (IsCompleted(i))
            label += $"  ·  {_bestCoins[i]} Münzen  ·  " + (_bestTimes[i] is { } t ? $"Bestzeit {FormatTime(t)}" : "geschafft");
        else if (_bestCoins[i] > 0) label += $"  ·  {_bestCoins[i]} Münzen";
        return label;
    }

    /// <summary>important: Treffer/Bonus/Checkpoint, wird nicht von Tipps überschrieben.</summary>
    private void ShowMessage(string text, float seconds = MessageSeconds, bool important = true)
    {
        Message = text;
        MessageTime = text == null ? 0f : seconds;
        _messageImportant = text != null && important;
    }

    private void EndScreen(Screen screen, string notice)
    {
        SetScreen(screen);
        Notice = notice;
    }

    public void OpenControls() => SetScreen(Screen.Controls);

    private void OpenSettings()
    {
        _settingsReturn = Screen;
        SetScreen(Screen.Settings);
    }

    private void SetScreen(Screen screen)
    {
        Screen = screen;
        Notice = screen == Screen.Controls ? ControlsText : null;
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
