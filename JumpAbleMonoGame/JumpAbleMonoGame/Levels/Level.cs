using System.Collections.Generic;
using JumpAbleMonoGame.Entities;
using Microsoft.Xna.Framework;
using MyGame.Physics;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Basisklasse aller Levels: enthält nur Aufbau und Physik, kein Zeichnen.
/// Abgeleitete Levels setzen in <see cref="Build"/> ihre Elemente mit den Hilfsmethoden.
/// Neu starten = neue Instanz erzeugen.
/// Im Leicht-Modus (<see cref="Easy"/>) gibt es Hilfsplattformen, zusätzliche Checkpoints,
/// weniger Stacheln, langsamere Wildschweine und eine nachsichtigere Steuerung.
/// </summary>
public abstract class Level
{
    /// <summary>Oberkante des normalen Bodens.</summary>
    public const int GroundY = 640;
    public const int GroundHeight = 80;

    public PlatformerPhysics Physics { get; } = new();
    public List<Platform> Platforms { get; } = new();
    public List<Coin> Coins { get; } = new();
    public List<Enemy> Enemies { get; } = new();
    public List<Rectangle> Hazards { get; } = new();
    public List<Rectangle> Checkpoints { get; } = new();
    public Rectangle Goal { get; private set; }
    /// <summary>Tipps, die erscheinen, sobald der Spieler X erreicht. {left}, {right}, {jump} werden durch die aktuelle Belegung ersetzt.</summary>
    public List<(int X, string Text)> Hints { get; } = new();

    /// <summary>Name, der beim Levelstart eingeblendet wird und in der Levelauswahl steht.</summary>
    public abstract string Name { get; }
    public abstract int Width { get; }
    public virtual int Height => 720;
    public abstract Vector2 PlayerStart { get; }
    public Vector2 PlayerSize { get; } = new(32, 48);

    /// <summary>Leicht-Modus (Einstellungen). Levels fragen das in <see cref="Build"/> ab.</summary>
    public bool Easy { get; }

    protected Level(bool easy)
    {
        Easy = easy;
        if (easy)
        {
            Physics.CoyoteTime = 0.15f;
            Physics.JumpBufferTime = 0.15f;
            Physics.InvulnerabilityTime = 1.5f;
        }
        Build();
        // Seitenwände, damit man nicht aus dem Level laufen kann
        Block(-40, -1000, 40, Height + 1000);
        Block(Width, -1000, 40, Height + 1000);
        // Wer ganz aus dem Bild fällt, ist im Abgrund
        Physics.KillY = Height;
        Physics.CreatePlayer(PlayerStart, PlayerSize.X, PlayerSize.Y);
    }

    protected abstract void Build();

    // TODO Background
    // TODO start and Pause Logic

    /// <summary>Tipp, der im HUD erscheint, sobald der Spieler x erreicht (aufsteigend anlegen).</summary>
    protected void Hint(int x, string text) => Hints.Add((x, text));

    /// <summary>Boden von x bis x+width. Lücken zwischen Bodenstücken sind Abgründe.</summary>
    protected void Ground(int x, int width) => Block(x, GroundY, width, GroundHeight);

    /// <summary>Schwebende Plattform, y = Oberkante.</summary>
    protected void Ledge(int x, int y, int width) => Block(x, y, width, 24);

    /// <summary>Fahrende Plattform, y = Oberkante. Fährt um (dx, dy) und zurück.
    /// Im Leicht-Modus 40 px breiter und langsamer.</summary>
    protected void MovingLedge(int x, int y, int width, int dx, int dy, float speed)
    {
        if (Easy) { x -= 20; width += 40; speed *= 0.7f; }
        Platforms.Add(new Platform(Physics, new Rectangle(x, y, width, 24), new Vector2(dx, dy), speed));
    }

    /// <summary>Bröckelnde Insel, y = Oberkante: bricht kurz nach dem Betreten weg und kommt nach 3 s wieder.
    /// Im Leicht-Modus 30 px breiter und hält länger.</summary>
    protected void CrumblingLedge(int x, int y, int width)
    {
        if (Easy) { x -= 15; width += 30; }
        Platforms.Add(new Platform(Physics, new Rectangle(x, y, width, 24), Easy ? 1.2f : 0.6f));
    }

    /// <summary>Fester Block (Stufe, Säule), y = Oberkante.</summary>
    protected void Block(int x, int y, int width, int height) =>
        Platforms.Add(new Platform(Physics, new Rectangle(x, y, width, height)));

    /// <summary>Reihe von Münzen, (x, y) = linke obere Ecke der ersten.</summary>
    protected void CoinRow(int x, int y, int count = 1, int spacing = 40)
    {
        for (int i = 0; i < count; i++)
            Coins.Add(new Coin(Physics, new Rectangle(x + i * spacing, y, 16, 16)));
    }

    /// <summary>Wildschwein, das auf einer Fläche mit Oberkante <paramref name="standY"/> läuft.
    /// Im Leicht-Modus läuft es langsamer.</summary>
    protected void Boar(int x, int standY, float speed,
        float minX = float.NegativeInfinity, float maxX = float.PositiveInfinity) =>
        Enemies.Add(new Enemy(Physics, new Rectangle(x, standY - 32, 40, 32),
            Easy ? speed * 0.6f : speed, minX, maxX));

    /// <summary>Stacheln, die auf einer Fläche mit Oberkante <paramref name="standY"/> liegen.</summary>
    protected void Spikes(int x, int standY, int width)
    {
        var r = new Rectangle(x, standY - 16, width, 16);
        Hazards.Add(r);
        Physics.AddHazard(r);
    }

    /// <summary>Checkpoint-Fahne auf einer Fläche mit Oberkante <paramref name="standY"/>. Nach einem Sturz geht es hier weiter.</summary>
    protected void Checkpoint(int x, int standY)
    {
        var r = new Rectangle(x, standY - 80, 40, 80);
        Checkpoints.Add(r);
        Physics.AddCheckpoint(r);
    }

    /// <summary>Ziel, das auf einer Fläche mit Oberkante <paramref name="standY"/> steht.</summary>
    protected void Finish(int x, int standY)
    {
        Goal = new Rectangle(x, standY - 80, 60, 80);
        Physics.AddGoal(Goal);
    }
}
