using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
 
namespace MyGame.Physics
{
    /// <summary>
    /// AABB-Plattformer-Physik: Schwerkraft, achsengetrennte Kollisionsauflösung
    /// gegen Static/Kinematic-Körper, Sensoren (Trigger) und Collision-Events.
    /// </summary>
    public sealed class MyPhysicsEngine : IPhysicsEngine
    {
        private readonly List<Body> _bodies = new List<Body>();
        private readonly List<IPhysicsBody> _bodyView = new List<IPhysicsBody>();
        private Dictionary<long, CollisionEvent> _contacts = new Dictionary<long, CollisionEvent>();
        private int _nextId = 1;
        private const float Skin = 0.01f;
        private const float MaxSubStep = 4f;
 
        public Vector2 Gravity { get; set; }
        public IReadOnlyList<IPhysicsBody> Bodies => _bodyView;
 
        public event Action<CollisionEvent> CollisionBegan;
        public event Action<CollisionEvent> CollisionEnded;
 
        public void Initialize() { }
 
        public IPhysicsBody CreateBody(BodyDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (def.Shape == null) throw new ArgumentException("BodyDefinition.Shape darf nicht null sein.");
 
            var body = new Body(_nextId++, def);
            _bodies.Add(body);
            _bodyView.Add(body);
            return body;
        }
 
        public void RemoveBody(IPhysicsBody body)
        {
            if (body is Body b)
            {
                _bodies.Remove(b);
                _bodyView.Remove(b);
                var keys = new List<long>();
                foreach (var kv in _contacts)
                    if (kv.Value.BodyA == b || kv.Value.BodyB == b) keys.Add(kv.Key);
                foreach (var k in keys) _contacts.Remove(k);
            }
        }
 
        public void Clear()
        {
            _bodies.Clear();
            _bodyView.Clear();
            _contacts.Clear();
        }
 
        public void Step(float dt)
        {
            foreach (var b in _bodies)
            {
                b.PreviousPosition = b.Position;
                b.PreviousRotation = b.Rotation;
            }

            foreach (var b in _bodies)
            {
                if (!b.IsAwake || b.BodyType == BodyType.Static) continue;
                if (b.BodyType == BodyType.Dynamic)
                {
                    var v = b.LinearVelocity + (Gravity * b.GravityScale + b.Force * b.InverseMass) * dt;
                    b.LinearVelocity = v / (1f + dt * b.LinearDamping);
                }
                // Achsen getrennt bewegen + auflösen: sauberes Landen, kein Hängenbleiben an Kanten.
                MoveAxis(b, new Vector2(b.LinearVelocity.X * dt, 0f));
                MoveAxis(b, new Vector2(0f, b.LinearVelocity.Y * dt));
            }

            UpdateContacts();

            foreach (var b in _bodies)
                b.ClearForces();
        }

        // shortcut: nur AABB (Rotation ignoriert), Dynamic kollidiert nur mit Static/Kinematic; reicht für Plattformer.
        private void MoveAxis(Body b, Vector2 delta)
        {
            if (delta == Vector2.Zero) return;
            // Unterschritte von max. MaxSubStep px verhindern Durchfallen bei hoher Geschwindigkeit.
            int n = Math.Max(1, (int)MathF.Ceiling(delta.Length() / MaxSubStep));
            Vector2 d = delta / n;
            for (int i = 0; i < n; i++)
            {
                b.Position += d;
                if (b.BodyType != BodyType.Dynamic || b.IsSensor) continue;
                bool hit = false;
                foreach (var o in _bodies)
                {
                    if (o == b || o.IsSensor || o.BodyType == BodyType.Dynamic || !ShouldCollide(b, o)) continue;
                    Aabb a = b.Bounds, s = o.Bounds;
                    if (!a.Overlaps(s, -Skin)) continue;
                    var v = b.LinearVelocity;
                    if (d.X != 0f)
                    {
                        b.Position += new Vector2(d.X > 0f ? s.Min.X - a.Max.X : s.Max.X - a.Min.X, 0f);
                        v.X = 0f;
                    }
                    else
                    {
                        b.Position += new Vector2(0f, d.Y > 0f ? s.Min.Y - a.Max.Y : s.Max.Y - a.Min.Y);
                        v.Y = 0f;
                    }
                    b.LinearVelocity = v;
                    hit = true;
                }
                if (hit) return;
            }
        }

        private void UpdateContacts()
        {
            var now = new Dictionary<long, CollisionEvent>();
            // shortcut: O(n²) Paartest, bei mehreren hundert Körpern auf Spatial Hash umstellen.
            for (int i = 0; i < _bodies.Count; i++)
                for (int j = i + 1; j < _bodies.Count; j++)
                {
                    Body a = _bodies[i], b = _bodies[j];
                    if (a.BodyType != BodyType.Dynamic && b.BodyType != BodyType.Dynamic) continue;
                    if (!ShouldCollide(a, b)) continue;
                    Aabb ba = a.Bounds, bb = b.Bounds;
                    if (!ba.Overlaps(bb, Skin)) continue; // berührend zählt als Kontakt (z. B. auf Boden stehen)
                    now[Key(a, b)] = MakeEvent(a, b, ba, bb);
                }

            foreach (var kv in _contacts)
                if (!now.ContainsKey(kv.Key)) RaiseCollisionEnded(kv.Value);
            foreach (var kv in now)
                if (!_contacts.ContainsKey(kv.Key)) RaiseCollisionBegan(kv.Value);
            _contacts = now;
        }

        private static CollisionEvent MakeEvent(Body a, Body b, Aabb ba, Aabb bb)
        {
            float ox = Math.Min(ba.Max.X, bb.Max.X) - Math.Max(ba.Min.X, bb.Min.X);
            float oy = Math.Min(ba.Max.Y, bb.Max.Y) - Math.Max(ba.Min.Y, bb.Min.Y);
            Vector2 diff = b.Position - a.Position;
            Vector2 normal = ox < oy ? new Vector2(Math.Sign(diff.X), 0f) : new Vector2(0f, Math.Sign(diff.Y));
            Vector2 point = (Vector2.Max(ba.Min, bb.Min) + Vector2.Min(ba.Max, bb.Max)) * 0.5f;
            return new CollisionEvent(a, b, normal, point, Math.Max(0f, Math.Min(ox, oy)));
        }

        private static long Key(Body a, Body b) => ((long)Math.Min(a.Id, b.Id) << 32) | (uint)Math.Max(a.Id, b.Id);

        private static bool ShouldCollide(Body a, Body b)
            => (a.CategoryBits & b.MaskBits) != 0 && (b.CategoryBits & a.MaskBits) != 0;

        public bool Raycast(Vector2 origin, Vector2 direction, float maxDistance, out RaycastHit hit)
        {
            // Nicht benötigt: Ground-Check läuft über QueryArea.
            hit = default;
            return false;
        }

        public IEnumerable<IPhysicsBody> QueryArea(Rectangle worldArea)
        {
            var area = new Aabb(new Vector2(worldArea.Left, worldArea.Top), new Vector2(worldArea.Right, worldArea.Bottom));
            var result = new List<IPhysicsBody>();
            foreach (var b in _bodies)
                if (b.Bounds.Overlaps(area, 0f)) result.Add(b);
            return result;
        }

        private void RaiseCollisionBegan(CollisionEvent e) => CollisionBegan?.Invoke(e);
        private void RaiseCollisionEnded(CollisionEvent e) => CollisionEnded?.Invoke(e);
 
        // ------------------------------------------------------------------
        // Interne Körper-Klasse. Felder bei Bedarf erweitern (Inertia, AABB, ...).
        // ------------------------------------------------------------------
        private static Vector2 LocalHalfExtents(PhysicsShape shape)
        {
            switch (shape)
            {
                case BoxShape box: return box.HalfExtents;
                case CircleShape c: return new Vector2(c.Radius);
                case PolygonShape p:
                    Vector2 m = Vector2.Zero;
                    foreach (var v in p.Vertices) m = Vector2.Max(m, new Vector2(Math.Abs(v.X), Math.Abs(v.Y)));
                    return m;
                default: throw new NotSupportedException(shape.GetType().Name);
            }
        }

        private readonly struct Aabb
        {
            public readonly Vector2 Min, Max;
            public Aabb(Vector2 min, Vector2 max) { Min = min; Max = max; }

            /// <summary>margin &gt; 0: Berührung zählt; margin &lt; 0: echte Überlappung nötig.</summary>
            public bool Overlaps(Aabb o, float margin)
                => Min.X < o.Max.X + margin && Max.X > o.Min.X - margin
                && Min.Y < o.Max.Y + margin && Max.Y > o.Min.Y - margin;
        }

        private sealed class Body : IPhysicsBody
        {
            public int Id { get; }
            public BodyType BodyType { get; }
            public PhysicsShape Shape { get; }
 
            public Vector2 Position { get; set; }
            public float Rotation { get; set; }
            public Vector2 LinearVelocity { get; set; }
            public float AngularVelocity { get; set; }
 
            public float Mass { get; }
            public float InverseMass { get; }
            public float Restitution { get; set; }
            public float Friction { get; set; }
            public float LinearDamping { get; }
            public float AngularDamping { get; }
            public float GravityScale { get; }
            public bool FixedRotation { get; }
            public bool IsSensor { get; set; }
            public bool IsAwake { get; set; } = true;
            public uint CategoryBits { get; }
            public uint MaskBits { get; }
 
            public Vector2 PreviousPosition { get; set; }
            public float PreviousRotation { get; set; }
            public object UserData { get; set; }
 
            public Vector2 Force;
            public float Torque;
 
            public Body(int id, BodyDefinition def)
            {
                Id = id;
                BodyType = def.BodyType;
                Shape = def.Shape;
                Position = PreviousPosition = def.Position;
                Rotation = PreviousRotation = def.Rotation;
                LinearVelocity = def.LinearVelocity;
                AngularVelocity = def.AngularVelocity;
                Restitution = def.Restitution;
                Friction = def.Friction;
                LinearDamping = def.LinearDamping;
                AngularDamping = def.AngularDamping;
                GravityScale = def.GravityScale;
                FixedRotation = def.FixedRotation;
                IsSensor = def.IsSensor;
                CategoryBits = def.CategoryBits;
                MaskBits = def.MaskBits;
                UserData = def.UserData;
 
                Vector2 size = LocalHalfExtents(Shape) * 2f;
                Mass = BodyType == BodyType.Dynamic ? Math.Max(size.X * size.Y * def.Density, 0.0001f) : 0f;
                InverseMass = Mass > 0f ? 1f / Mass : 0f;
            }
 
            public void ApplyForce(Vector2 force) => Force += force;
 
            public void ApplyForce(Vector2 force, Vector2 worldPoint)
            {
                Force += force;
                Vector2 r = worldPoint - Position;
                Torque += r.X * force.Y - r.Y * force.X;
            }
 
            public void ApplyImpulse(Vector2 impulse) => LinearVelocity += impulse * InverseMass;
 
            public void ApplyImpulse(Vector2 impulse, Vector2 worldPoint)
            {
                LinearVelocity += impulse * InverseMass;
            }
 
            public void ApplyTorque(float torque) => Torque += torque;
 
            public Aabb Bounds
            {
                get
                {
                    Vector2 h = LocalHalfExtents(Shape);
                    return new Aabb(Position - h, Position + h);
                }
            }

            public void ClearForces()
            {
                Force = Vector2.Zero;
                Torque = 0f;
            }
        }
    }
}
 