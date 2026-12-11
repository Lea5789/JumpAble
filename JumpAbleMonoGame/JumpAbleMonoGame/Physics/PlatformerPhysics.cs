using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace MyGame.Physics
{
    /// <summary>Art eines Körpers, steht in <see cref="IPhysicsBody.UserData"/>.</summary>
    public enum BodyKind { Player, Platform, Hazard, Enemy, Coin, Goal, Checkpoint }

    /// <summary>Zustand der Spielfigur für das Animationssystem.</summary>
    public enum PlayerState { Idle, Run, Jump, Fall, Hurt, Dead }

    /// <summary>
    /// Spielregeln eines Levels auf Basis von <see cref="PhysicsWorld"/>: Steuerung, Sprung,
    /// Gegner-Patrouille, Schaden, Münzen, Ziel. Pro Level eine Instanz.
    /// Input setzt <see cref="MoveInput"/>/<see cref="Jump"/>, UI/Animation lesen Properties/Events.
    /// </summary>
    public sealed class PlatformerPhysics
    {
        public float MoveSpeed { get; set; } = 220f;          // px/s
        public float JumpSpeed { get; set; } = 520f;          // px/s
        public float CoyoteTime { get; set; } = 0.1f;         // s nach Verlassen der Kante noch springen
        public float JumpBufferTime { get; set; } = 0.1f;     // s Sprung vor der Landung merken
        public float InvulnerabilityTime { get; set; } = 1f;  // s nach Treffer
        public float StompBounce { get; set; } = 0.6f;        // Anteil von JumpSpeed beim Abprallen vom Gegner
        public int MaxLives { get; set; } = 3;
        public float JumpCut { get; set; } = 0.45f;           // Sprungtaste früh losgelassen: Aufwärtstempo × JumpCut
        /// <summary>Fällt die Oberkante des Spielers unter diese Höhe (Abgrund), kostet das ein Leben und er startet am letzten Checkpoint.</summary>
        public float KillY { get; set; } = float.PositiveInfinity;

        public PhysicsWorld World { get; } = new PhysicsWorld(new MyPhysicsEngine());
        public IPhysicsBody Player { get; private set; }

        public Vector2 PlayerPosition => Player?.Position ?? Vector2.Zero;
        public Vector2 PlayerVelocity => Player?.LinearVelocity ?? Vector2.Zero;
        public bool IsGrounded { get; private set; }
        /// <summary>Setzbar, z. B. wenn die Leben-Einstellung nach dem Levelaufbau angewendet wird.</summary>
        public int Lives { get; set; }
        /// <summary>Hier startet der Spieler nach einem Sturz in den Abgrund neu (Levelstart oder letzter Checkpoint).</summary>
        public Vector2 RespawnPoint { get; private set; }
        public int Coins { get; private set; }
        public bool IsInvulnerable => _invulnerable > 0f;
        public bool IsDead => Player != null && Lives <= 0;
        public bool IsLevelComplete { get; private set; }
        /// <summary>Blickrichtung, bleibt beim Stehenbleiben erhalten (Sprite spiegeln).</summary>
        public bool FacingRight { get; private set; } = true;

        public PlayerState State =>
            IsDead ? PlayerState.Dead
            : IsInvulnerable ? PlayerState.Hurt
            : !IsGrounded ? (PlayerVelocity.Y < 0f ? PlayerState.Jump : PlayerState.Fall)
            : PlayerVelocity.X != 0f ? PlayerState.Run
            : PlayerState.Idle;

        /// <summary>-1 = links, 0 = stehen, 1 = rechts. Vom Input-System pro Frame setzen.</summary>
        public float MoveInput { get; set; }

        /// <summary>Sprungtaste gehalten? Loslassen beim Aufsteigen macht den Sprung kürzer. Standard true = immer voller Sprung.</summary>
        public bool JumpHeld { get; set; } = true;

        public event Action Jumped;
        public event Action<int> CoinCollected;    // neue Münzanzahl
        public event Action<int> PlayerDamaged;    // verbleibende Leben
        public event Action PlayerDied;
        public event Action<IPhysicsBody> EnemyKilled;   // Gegner durch Draufspringen besiegt
        public event Action LevelCompleted;
        public event Action CheckpointReached;

        private readonly List<(IPhysicsBody Body, float MinX, float MaxX)> _enemies = new();
        private float _coyote, _jumpBuffer, _invulnerable;
        private bool _jumpRising; // steigt durch eigenen Sprung (nicht durch Abprallen), darf gekürzt werden

        public PlatformerPhysics()
        {
            World.BeforeStep += BeforeStep;
            World.AfterStep += AfterStep;
        }

        public void Update(GameTime gameTime) => World.Update(gameTime);

        /// <summary>Sprung anfordern (Taste gedrückt). Greift bis zu JumpBufferTime später.</summary>
        public void Jump() => _jumpBuffer = JumpBufferTime;

        public IPhysicsBody CreatePlayer(Vector2 center, float width, float height)
        {
            if (Player != null) World.RemoveBody(Player);
            Player = World.CreateBody(new BodyDefinition
            {
                Position = center,
                Shape = new BoxShape(width, height),
                FixedRotation = true,
                UserData = BodyKind.Player
            });
            Lives = MaxLives;
            RespawnPoint = center;
            return Player;
        }

        public IPhysicsBody AddPlatform(Rectangle r) => Add(r, BodyType.Static, BodyKind.Platform, false);
        public IPhysicsBody AddHazard(Rectangle r) => Add(r, BodyType.Static, BodyKind.Hazard, true);
        public IPhysicsBody AddCoin(Rectangle r) => Add(r, BodyType.Static, BodyKind.Coin, true);
        public IPhysicsBody AddGoal(Rectangle r) => Add(r, BodyType.Static, BodyKind.Goal, true);
        public IPhysicsBody AddCheckpoint(Rectangle r) => Add(r, BodyType.Static, BodyKind.Checkpoint, true);

        /// <summary>Gegner läuft mit speed (px/s, Vorzeichen = Startrichtung) und dreht an minX/maxX, Wänden und Kanten um.</summary>
        public IPhysicsBody AddEnemy(Rectangle r, float speed,
            float minX = float.NegativeInfinity, float maxX = float.PositiveInfinity)
        {
            var body = Add(r, BodyType.Kinematic, BodyKind.Enemy, true);
            body.LinearVelocity = new Vector2(speed, 0f);
            _enemies.Add((body, minX, maxX));
            return body;
        }

        private IPhysicsBody Add(Rectangle r, BodyType type, BodyKind kind, bool sensor) =>
            World.CreateBody(new BodyDefinition
            {
                BodyType = type,
                Shape = new BoxShape(r.Width, r.Height),
                Position = new Vector2(r.X + r.Width / 2f, r.Y + r.Height / 2f),
                IsSensor = sensor,
                UserData = kind
            });

        private void BeforeStep(float dt)
        {
            foreach (var (e, minX, maxX) in _enemies)
                Patrol(e, minX, maxX);

            if (Player == null) return;
            _coyote = IsGrounded ? CoyoteTime : _coyote - dt;
            _jumpBuffer -= dt;
            _invulnerable -= dt;

            bool active = !IsDead && !IsLevelComplete;
            var v = Player.LinearVelocity;
            v.X = active ? MathHelper.Clamp(MoveInput, -1f, 1f) * MoveSpeed : 0f;
            if (active && _jumpBuffer > 0f && _coyote > 0f)
            {
                v.Y = -JumpSpeed;
                _jumpBuffer = _coyote = 0f;
                IsGrounded = false;
                _jumpRising = true;
                Jumped?.Invoke();
            }
            if (v.Y >= 0f) _jumpRising = false;
            else if (_jumpRising && !JumpHeld)
            {
                v.Y *= JumpCut;
                _jumpRising = false;
            }
            if (v.X != 0f) FacingRight = v.X > 0f;
            Player.LinearVelocity = v;
        }

        private void Patrol(IPhysicsBody e, float minX, float maxX)
        {
            float dir = Math.Sign(e.LinearVelocity.X);
            if (dir == 0f) return;
            Vector2 half = ((BoxShape)e.Shape).HalfExtents, p = e.Position;
            float front = p.X + dir * (half.X + 1f);
            bool atBound = dir < 0f ? p.X - half.X <= minX : p.X + half.X >= maxX;
            bool wall = IsSolid(Rect(front, p.Y - half.Y + 2f, 1f, 2f * half.Y - 4f));
            bool edge = !IsSolid(Rect(front, p.Y + half.Y, 1f, 2f));
            if (atBound || wall || edge) e.LinearVelocity = -e.LinearVelocity;
        }

        private void AfterStep(float dt)
        {
            if (Player == null) return;
            Vector2 half = ((BoxShape)Player.Shape).HalfExtents, p = Player.Position;
            // Streifen direkt unter den Füßen, seitlich 1px eingerückt, damit Wände nicht als Boden zählen.
            IsGrounded = Player.LinearVelocity.Y >= 0f
                && IsSolid(Rect(p.X - half.X + 1f, p.Y + half.Y, 2f * half.X - 2f, 1f));

            if (!IsDead && !IsLevelComplete && p.Y - half.Y > KillY)
            {
                FallIntoPit();
                return;
            }

            // Vor der Schleife merken: Draufspringen setzt die Geschwindigkeit nach oben (mehrere Gegner gleichzeitig).
            bool falling = Player.LinearVelocity.Y > 0f;
            // ToList: Münzen werden während der Schleife entfernt.
            foreach (var b in World.QueryArea(Rect(p.X - half.X, p.Y - half.Y, 2f * half.X, 2f * half.Y)).ToList())
            {
                switch (b.UserData)
                {
                    case BodyKind.Coin:
                        World.RemoveBody(b);
                        Coins++;
                        CoinCollected?.Invoke(Coins);
                        break;
                    case BodyKind.Hazard:
                        Damage();
                        break;
                    case BodyKind.Enemy when IsDead || IsLevelComplete:
                        break;
                    // Nach einem Treffer (unverwundbar) zählt Landen auf dem Gegner nicht: sonst tötet
                    // ihn der Rückstoß-Hüpfer automatisch.
                    case BodyKind.Enemy when falling && !IsInvulnerable && IsStomp(b):
                        KillEnemy(b);
                        break;
                    case BodyKind.Enemy:
                        Damage();
                        break;
                    case BodyKind.Checkpoint:
                        var c = b.Position + new Vector2(0f, ((BoxShape)b.Shape).HalfExtents.Y - half.Y);
                        if (RespawnPoint != c)
                        {
                            RespawnPoint = c;
                            CheckpointReached?.Invoke();
                        }
                        break;
                    case BodyKind.Goal when !IsLevelComplete && !IsDead:
                        IsLevelComplete = true;
                        LevelCompleted?.Invoke();
                        break;
                }
            }
        }

        /// <summary>
        /// Von oben getroffen: Spieler fällt (prüft der Aufrufer) und seine Füße waren im letzten Schritt noch über der Oberkante des Gegners.
        /// Alles andere (seitlich, von unten) ist ein Treffer für den Spieler.
        /// </summary>
        private bool IsStomp(IPhysicsBody enemy)
        {
            const float tolerance = 4f; // px, gleicht schräges Auftreffen und Rundung aus
            float playerHalfH = ((BoxShape)Player.Shape).HalfExtents.Y;
            float enemyTop = enemy.PreviousPosition.Y - ((BoxShape)enemy.Shape).HalfExtents.Y;
            return Player.PreviousPosition.Y + playerHalfH <= enemyTop + tolerance;
        }

        private void KillEnemy(IPhysicsBody enemy)
        {
            World.RemoveBody(enemy);
            _enemies.RemoveAll(e => e.Body == enemy);
            Player.LinearVelocity = new Vector2(Player.LinearVelocity.X, -JumpSpeed * StompBounce);
            _jumpRising = false;
            EnemyKilled?.Invoke(enemy);
        }

        private void FallIntoPit()
        {
            Lives--;
            Player.LinearVelocity = Vector2.Zero;
            _jumpRising = false;
            PlayerDamaged?.Invoke(Lives);
            if (Lives <= 0)
            {
                Lives = 0;
                PlayerDied?.Invoke();
                return;
            }
            Player.Position = RespawnPoint;
            _invulnerable = InvulnerabilityTime;
        }

        private void Damage()
        {
            if (IsInvulnerable || IsDead || IsLevelComplete) return;
            Lives--;
            _invulnerable = InvulnerabilityTime;
            Player.LinearVelocity = new Vector2(Player.LinearVelocity.X, -JumpSpeed * 0.5f); // kleiner Rückstoß
            _jumpRising = false;
            PlayerDamaged?.Invoke(Lives);
            if (Lives == 0) PlayerDied?.Invoke();
        }

        private bool IsSolid(Rectangle area) =>
            World.QueryArea(area).Any(b => !b.IsSensor && b.BodyType != BodyType.Dynamic);

        private static Rectangle Rect(float x, float y, float w, float h)
        {
            int left = (int)MathF.Floor(x), top = (int)MathF.Floor(y);
            return new Rectangle(left, top, Math.Max(1, (int)MathF.Ceiling(x + w) - left), Math.Max(1, (int)MathF.Ceiling(y + h) - top));
        }
    }
}
