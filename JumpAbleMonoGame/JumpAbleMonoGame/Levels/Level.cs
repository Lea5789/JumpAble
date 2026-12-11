using System.Collections.Generic;
using JumpAbleMonoGame.Entities;
using Microsoft.Xna.Framework;
using MyGame.Physics;

namespace JumpAbleMonoGame.Levels;

/// <summary>
/// Basisklasse aller Levels: enthält nur Aufbau und Physik, kein Zeichnen.
/// Abgeleitete Levels setzen in <see cref="Build"/> ihre Elemente mit den Hilfsmethoden.
/// Neu starten = neue Instanz erzeugen.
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
    public Rectangle Goal { get; private set; }

    public abstract int Width { get; }
    public virtual int Height => 720;
    public abstract Vector2 PlayerStart { get; }
    public Vector2 PlayerSize { get; } = new(32, 48);

    protected Level()
    {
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

    /// <summary>Boden von x bis x+width. Lücken zwischen Bodenstücken sind Abgründe.</summary>
    protected void Ground(int x, int width) => Block(x, GroundY, width, GroundHeight);

    /// <summary>Schwebende Plattform, y = Oberkante.</summary>
    protected void Ledge(int x, int y, int width) => Block(x, y, width, 24);

    /// <summary>Fester Block (Stufe, Säule), y = Oberkante.</summary>
    protected void Block(int x, int y, int width, int height) =>
        Platforms.Add(new Platform(Physics, new Rectangle(x, y, width, height)));

    /// <summary>Reihe von Münzen, (x, y) = linke obere Ecke der ersten.</summary>
    protected void CoinRow(int x, int y, int count = 1, int spacing = 40)
    {
        for (int i = 0; i < count; i++)
            Coins.Add(new Coin(Physics, new Rectangle(x + i * spacing, y, 16, 16)));
    }

    /// <summary>Wildschwein, das auf einer Fläche mit Oberkante <paramref name="standY"/> läuft.</summary>
    protected void Boar(int x, int standY, float speed,
        float minX = float.NegativeInfinity, float maxX = float.PositiveInfinity) =>
        Enemies.Add(new Enemy(Physics, new Rectangle(x, standY - 32, 40, 32), speed, minX, maxX));

    /// <summary>Stacheln, die auf einer Fläche mit Oberkante <paramref name="standY"/> liegen.</summary>
    protected void Spikes(int x, int standY, int width)
    {
        var r = new Rectangle(x, standY - 16, width, 16);
        Hazards.Add(r);
        Physics.AddHazard(r);
    }

    /// <summary>Ziel, das auf einer Fläche mit Oberkante <paramref name="standY"/> steht.</summary>
    protected void Finish(int x, int standY)
    {
        Goal = new Rectangle(x, standY - 80, 60, 80);
        Physics.AddGoal(Goal);
    }
}
