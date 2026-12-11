using System.Linq;
using Microsoft.Xna.Framework;
using MyGame.Physics;

namespace JumpAbleMonoGame.Entities;

/// <summary>Münze (Sensor): Berührt der Spieler sie, wird sie eingesammelt und aus der Welt entfernt.</summary>
public class Coin
{
    private readonly PhysicsWorld _world;

    public IPhysicsBody Body { get; }
    public Rectangle Bounds { get; }

    /// <summary>True, sobald der Spieler die Münze berührt hat. Dann nicht mehr zeichnen.</summary>
    public bool IsCollected => !_world.Bodies.Contains(Body);

    public Coin(PlatformerPhysics physics, Rectangle bounds)
    {
        _world = physics.World;
        Bounds = bounds;
        Body = physics.AddCoin(bounds);
    }

    // TODO add coin content
}
