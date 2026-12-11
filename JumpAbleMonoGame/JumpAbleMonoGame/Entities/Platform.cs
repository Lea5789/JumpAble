using Microsoft.Xna.Framework;
using MyGame.Physics;

namespace JumpAbleMonoGame.Entities;

/// <summary>Fester Block: Spieler und Gegner stehen darauf und laufen nicht durch.</summary>
public class Platform
{
    public IPhysicsBody Body { get; }
    public Rectangle Bounds { get; }

    public Platform(PlatformerPhysics physics, Rectangle bounds)
    {
        Bounds = bounds;
        Body = physics.AddPlatform(bounds);
    }

    // TODO add platform content
}
