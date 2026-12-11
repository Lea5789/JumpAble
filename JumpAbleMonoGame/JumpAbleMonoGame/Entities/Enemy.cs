using System.Linq;
using Microsoft.Xna.Framework;
using MyGame.Physics;

namespace JumpAbleMonoGame.Entities;

/// <summary>
/// Wildschwein: läuft hin und her und dreht an Wänden, Kanten und minX/maxX um.
/// Springt der Spieler von oben drauf, stirbt es (<see cref="PlatformerPhysics.EnemyKilled"/>).
/// Berührt der Spieler es seitlich, verliert er ein Leben (<see cref="PlatformerPhysics.PlayerDamaged"/>).
/// </summary>
public class Enemy
{
    private readonly PhysicsWorld _world;

    public IPhysicsBody Body { get; }
    public Vector2 Size { get; }

    public Vector2 Position => Body.Position;

    /// <summary>True, sobald der Spieler draufgesprungen ist. Dann nicht mehr zeichnen.</summary>
    public bool IsDead => !_world.Bodies.Contains(Body);
    public bool FacingRight => Body.LinearVelocity.X > 0f;

    /// <summary>Aktuelle Hitbox in Weltkoordinaten (zum Zeichnen).</summary>
    public Rectangle Bounds => new(
        (int)(Position.X - Size.X / 2f), (int)(Position.Y - Size.Y / 2f), (int)Size.X, (int)Size.Y);

    /// <param name="speed">px/s, Vorzeichen = Startrichtung.</param>
    public Enemy(PlatformerPhysics physics, Rectangle bounds, float speed,
        float minX = float.NegativeInfinity, float maxX = float.PositiveInfinity)
    {
        _world = physics.World;
        Size = new Vector2(bounds.Width, bounds.Height);
        Body = physics.AddEnemy(bounds, speed, minX, maxX);
    }

    // TODO add Wildschwein content
}
