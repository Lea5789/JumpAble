using Microsoft.Xna.Framework;
using MyGame.Physics;

namespace JumpAbleMonoGame.Entities;

/// <summary>Fester Block: Spieler und Gegner stehen darauf und laufen nicht durch.
/// Bewegliche Plattformen fahren hin und her, <see cref="Bounds"/> folgt dem Körper.</summary>
public class Platform
{
    private readonly Point _size;

    public IPhysicsBody Body { get; }
    public bool IsMoving { get; }
    /// <summary>Bröckelnde Insel, sonst null.</summary>
    public CrumblingPlatform Crumble { get; }

    /// <summary>Aktuelle Lage in Weltkoordinaten.</summary>
    public Rectangle Bounds => new((int)System.MathF.Round(Body.Position.X - _size.X / 2f),
        (int)System.MathF.Round(Body.Position.Y - _size.Y / 2f), _size.X, _size.Y);

    public Platform(PlatformerPhysics physics, Rectangle bounds)
    {
        _size = bounds.Size;
        Body = physics.AddPlatform(bounds);
    }

    /// <summary>Bröckelnde Insel: wackelt unter dem Spieler, bricht weg und kommt wieder.</summary>
    public Platform(PlatformerPhysics physics, Rectangle bounds, float crumbleDelay)
    {
        _size = bounds.Size;
        Crumble = physics.AddCrumblingPlatform(bounds, crumbleDelay);
        Body = Crumble.Body;
    }

    /// <summary>Bewegliche Plattform: fährt von <paramref name="bounds"/> um <paramref name="travel"/> und zurück.</summary>
    public Platform(PlatformerPhysics physics, Rectangle bounds, Vector2 travel, float speed)
    {
        _size = bounds.Size;
        IsMoving = true;
        Body = physics.AddMovingPlatform(bounds, travel, speed);
    }
}
