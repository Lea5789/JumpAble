using System;
using Microsoft.Xna.Framework;

namespace MyGame.Physics
{
    /// <summary>Schneller Funktionstest ohne Grafik. Wirft bei Fehler eine Exception.</summary>
    public static class PhysicsSelfCheck
    {
        public static void Run()
        {
            var p = new PlatformerPhysics();
            p.AddPlatform(new Rectangle(0, 400, 1000, 32));
            p.CreatePlayer(new Vector2(100, 100), 32, 48);
            Steps(p, 120);
            Check(p.IsGrounded && Math.Abs(p.PlayerPosition.Y + 24 - 400) < 0.1f, "landet auf Plattform");
            Check(p.State == PlayerState.Idle, "Zustand Idle");

            // Coyote-Time: kurz nach Verlassen der Kante springen geht noch
            var q = new PlatformerPhysics();
            q.AddPlatform(new Rectangle(0, 400, 100, 32));
            q.CreatePlayer(new Vector2(80, 376), 32, 48);
            q.MoveInput = 1;
            for (int i = 0; i < 60 && q.IsGrounded | i == 0; i++) Steps(q, 1);
            Steps(q, 2);
            q.Jump();
            Steps(q, 1);
            Check(q.PlayerVelocity.Y < 0, "Coyote-Sprung");

            p.Jump();
            Steps(p, 1);
            Check(p.PlayerVelocity.Y < 0 && !p.IsGrounded && p.State == PlayerState.Jump, "springt");
            Steps(p, 120);

            // Schneller Fall durch dünne Plattform darf nicht durchtunneln
            var f = new PlatformerPhysics();
            f.AddPlatform(new Rectangle(0, 400, 200, 4));
            f.CreatePlayer(new Vector2(100, 0), 32, 48).LinearVelocity = new Vector2(0, 3000);
            Steps(f, 60);
            Check(f.IsGrounded, "kein Durchfallen");

            p.AddCoin(new Rectangle(140, 350, 16, 16));
            p.MoveInput = 1;
            Steps(p, 30);
            Check(p.Coins == 1 && p.State == PlayerState.Run && p.FacingRight, "Münze eingesammelt");

            p.AddHazard(new Rectangle(300, 380, 600, 20));
            Steps(p, 30);
            Check(p.Lives == p.MaxLives - 1 && p.State == PlayerState.Hurt, "Schaden + Unverwundbarkeit");

            var e = new PlatformerPhysics();
            e.AddPlatform(new Rectangle(0, 400, 200, 32));
            var enemy = e.AddEnemy(new Rectangle(150, 368, 32, 32), 100);
            Steps(e, 60);
            Check(enemy.LinearVelocity.X < 0 && enemy.Position.X <= 200, "Gegner dreht an Kante");

            // Entities aus dem Entities-Ordner
            var w = new PlatformerPhysics();
            new JumpAbleMonoGame.Entities.Platform(w, new Rectangle(0, 400, 1000, 32));
            var coin = new JumpAbleMonoGame.Entities.Coin(w, new Rectangle(140, 350, 16, 16));
            var boar = new JumpAbleMonoGame.Entities.Enemy(w, new Rectangle(400, 368, 32, 32), -100, minX: 300);
            w.CreatePlayer(new Vector2(100, 376), 32, 48);
            w.MoveInput = 1;
            Steps(w, 30);
            Check(coin.IsCollected && w.Coins == 1, "Entity-Münze eingesammelt");
            for (int i = 0; i < 90 && w.Lives == w.MaxLives; i++) Steps(w, 1);
            Check(w.Lives < w.MaxLives && !boar.IsDead, "seitlicher Treffer: Schaden, Gegner lebt");
            Steps(w, 50); // Rückstoß-Hüpfer und Landen, noch unverwundbar
            Check(!boar.IsDead, "Rückstoß nach Treffer tötet Gegner nicht");
            Check(boar.Bounds.Left >= 299, "Entity-Gegner dreht an minX");

            // Von oben draufspringen: Gegner stirbt, Spieler prallt ab und verliert kein Leben
            var s = new PlatformerPhysics();
            new JumpAbleMonoGame.Entities.Platform(s, new Rectangle(0, 400, 1000, 32));
            var stomped = new JumpAbleMonoGame.Entities.Enemy(s, new Rectangle(84, 368, 32, 32), 0);
            s.CreatePlayer(new Vector2(100, 200), 32, 48);
            for (int i = 0; i < 120 && !stomped.IsDead; i++) Steps(s, 1);
            Check(stomped.IsDead && s.Lives == s.MaxLives && s.PlayerVelocity.Y < 0, "Gegner durch Draufspringen besiegt");

            // Level1: Start steht auf Boden, Abgrund kostet ein Leben und setzt an den Start zurück
            var lvl = new JumpAbleMonoGame.Levels.Level1();
            Steps(lvl.Physics, 30);
            Check(lvl.Physics.IsGrounded && !lvl.Physics.IsDead, "Level1: Start auf Boden");
            lvl.Physics.Player.Position = new Vector2(980, 300); // über dem ersten Abgrund
            for (int i = 0; i < 180 && lvl.Physics.Lives == lvl.Physics.MaxLives; i++) Steps(lvl.Physics, 1);
            Check(lvl.Physics.Lives == lvl.Physics.MaxLives - 1 && !lvl.Physics.IsDead
                && lvl.Physics.PlayerPosition == lvl.PlayerStart, "Abgrund: ein Leben weg, zurück zum Start");

            p.AddGoal(new Rectangle(0, 0, 2000, 400));
            Steps(p, 1);
            Check(p.IsLevelComplete, "Ziel erreicht");
        }

        private static void Steps(PlatformerPhysics p, int n)
        {
            for (int i = 0; i < n; i++) p.World.StepOnce();
        }

        private static void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("PhysicsSelfCheck fehlgeschlagen: " + what);
        }
    }
}
