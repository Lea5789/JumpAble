using System;
using System.Collections.Generic;
using JumpAbleMonoGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MyGame.Physics;

namespace JumpAbleMonoGame;

/// <summary>
/// MonoGame-Hülle: liest Eingaben, gibt sie an <see cref="GameJumpAble"/> weiter und zeichnet.
/// Grafiken aus Content/ (erzeugt von Content/Raw/make_sprites.py).
/// Töne vorläufig erzeugt, bis Audio vom Design kommt.
/// F1 zeigt die Physik-Umrisse.
/// </summary>
public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel, _background, _grass, _dirt, _island, _coin, _knight, _boar, _shadow, _spikes, _checkpoint, _goal;
    private SpriteFont _font;
    private PhysicsDebugDrawer _debugDrawer;
    private bool _showDebug;

    private readonly GameJumpAble _game = new();
    private readonly Dictionary<Sfx, SoundEffect> _sounds = new();
    private float _cameraX;

    // Frame-Größen der Sprite-Sheets und Grasoberkanten der Kacheln (Ausgabe von make_sprites.py)
    private const int KnightW = 74, KnightH = 96, KnightCols = 8;
    private const int BoarW = 72, BoarH = 61;
    private const int GrassSurface = 24, IslandSurface = 39;

    // Wann welches Wildschwein besiegt wurde, für die Todesanimation; gilt nur für _deathLevel
    private readonly Dictionary<Entities.Enemy, double> _deaths = new();
    private Levels.Level _deathLevel;

    private KeyboardState _previousKeys;
    private GamePadState _previousPad;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        Content.RootDirectory = "Content";
        IsMouseVisible = false; // Bedienung nur per Tastatur/Controller
        Window.Title = "JumpAble";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _font = Content.Load<SpriteFont>("Font");
        _background = Content.Load<Texture2D>("Background");
        _grass = Content.Load<Texture2D>("Grass");
        _island = Content.Load<Texture2D>("Island");
        _coin = Content.Load<Texture2D>("Coin");
        _knight = Content.Load<Texture2D>("Knight");
        _boar = Content.Load<Texture2D>("Boar");
        _dirt = Content.Load<Texture2D>("Dirt");
        _shadow = Content.Load<Texture2D>("Shadow");
        _spikes = Content.Load<Texture2D>("Spikes");
        _checkpoint = Content.Load<Texture2D>("Checkpoint");
        _goal = Content.Load<Texture2D>("Goal");
        _debugDrawer = new PhysicsDebugDrawer(GraphicsDevice);
        LoadSounds();
        _game.Sound += sfx => { if (_sounds.TryGetValue(sfx, out var s)) s.Play(0.5f, 0f, 0f); };
    }

    // shortcut: erzeugte Pieptöne statt Audiodateien, durch echte Sounds aus dem Content ersetzen, wenn es sie gibt.
    private void LoadSounds()
    {
        try
        {
            _sounds[Sfx.Menu] = Tone(660, 660, 0.05f);
            _sounds[Sfx.Jump] = Tone(400, 800, 0.12f);
            _sounds[Sfx.Coin] = Tone(990, 1320, 0.1f);
            _sounds[Sfx.Hurt] = Tone(300, 120, 0.25f);
            _sounds[Sfx.Stomp] = Tone(200, 500, 0.1f);
            _sounds[Sfx.Goal] = Tone(520, 1040, 0.5f);
            _sounds[Sfx.GameOver] = Tone(400, 80, 0.7f);
            _sounds[Sfx.Checkpoint] = Tone(700, 1400, 0.25f);
        }
        catch (NoAudioHardwareException)
        {
            _sounds.Clear(); // ohne Audiogerät einfach stumm spielen
        }
    }

    /// <summary>Rechteckton mit Frequenzverlauf von f0 nach f1 und kurzem Ausblenden.</summary>
    private static SoundEffect Tone(float f0, float f1, float seconds)
    {
        const int rate = 22050;
        int n = (int)(rate * seconds);
        var data = new byte[n * 2];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += (f0 + (f1 - f0) * t) / rate;
            short v = (short)((phase % 1 < 0.5 ? 1 : -1) * 6000 * (1 - t));
            data[2 * i] = (byte)v;
            data[2 * i + 1] = (byte)(v >> 8);
        }
        return new SoundEffect(data, rate, AudioChannels.Mono);
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();
        var pad = GamePad.GetState(PlayerIndex.One);

        if (keys.IsKeyDown(Keys.F1) && _previousKeys.IsKeyUp(Keys.F1)) _showDebug = !_showDebug;
        // Fenster verlässt den Fokus: automatisch pausieren
        if (!IsActive && _game.Screen == Screen.Playing) _game.Pause();

        _game.Update((float)gameTime.ElapsedGameTime.TotalSeconds, new Input(keys, _previousKeys, pad, _previousPad));
        if (_game.ExitRequested) Exit();
        if (_graphics.IsFullScreen != _game.Fullscreen)
        {
            _graphics.IsFullScreen = _game.Fullscreen;
            _graphics.ApplyChanges();
        }

        if (_game.Level is { } level)
        {
            // Kamera folgt dem Spieler horizontal
            float viewW = GraphicsDevice.Viewport.Width;
            _cameraX = MathHelper.Clamp(level.Physics.PlayerPosition.X - viewW / 2f, 0f, Math.Max(0f, level.Width - viewW));
        }

        _previousKeys = keys;
        _previousPad = pad;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Palette.Background);
        DrawBackground();

        if (_game.Level != null && _game.Screen != Screen.MainMenu)
        {
            DrawLevel(gameTime);
            DrawHud();
        }

        if (_game.CurrentMenu is { } menu)
        {
            _spriteBatch.Begin();
            DrawMenu(menu);
            _spriteBatch.End();
        }

        base.Draw(gameTime);
    }

    private void DrawLevel(GameTime gameTime)
    {
        var level = _game.Level;
        var physics = level.Physics;

        var camera = Matrix.CreateTranslation(-MathF.Round(_cameraX), 0f, 0f);
        _spriteBatch.Begin(transformMatrix: camera, samplerState: SamplerState.PointWrap); // Wrap: Erde und Stacheln kacheln sich selbst

        double t = gameTime.TotalGameTime.TotalSeconds;
        // Erst Pfeiler (16 px in den Boden verlängert), dann der Boden darüber: sein Gras wächst über den Pfeilerfuß
        foreach (var p in level.Platforms)
            if (p.Bounds.Height <= 24) DrawLedge(p.Bounds);
            else if (p.Bounds.Top != Levels.Level.GroundY)
                DrawBlock(p.Bounds.Bottom == Levels.Level.GroundY ? p.Bounds with { Height = p.Bounds.Height + 16 } : p.Bounds);
        foreach (var p in level.Platforms)
            if (p.Bounds.Top == Levels.Level.GroundY) DrawBlock(p.Bounds);
        // Stacheln 8 px länger gezeichnet, der Fuß steckt im Grasband (nur Grafik, Hitbox bleibt)
        foreach (var h in level.Hazards)
            _spriteBatch.Draw(_spikes, new Rectangle(h.X, h.Y, h.Width, h.Height + 8), new Rectangle(0, 0, h.Width, h.Height + 8), Color.White);
        // Erreichter Checkpoint: Banner oben und grün, sonst unten und grau (Frame 1 / 0)
        foreach (var cp in level.Checkpoints)
            _spriteBatch.Draw(_checkpoint, cp, new Rectangle(physics.RespawnPoint.X == cp.Center.X ? 40 : 0, 0, 40, 80), Color.White);
        _spriteBatch.Draw(_goal, level.Goal, new Rectangle((int)(t * 3) % 2 * 60, 0, 60, 80), Color.White);
        foreach (var c in level.Coins)
        {
            if (c.IsCollected) continue;
            // Münze dreht sich: Breite schwingt, Versatz je Position, damit nicht alle gleich drehen
            var b = c.Bounds;
            int w = Math.Max(2, (int)(24 * MathF.Abs(MathF.Cos((float)t * 3f + b.X * 0.01f))));
            _spriteBatch.Draw(_coin, new Rectangle(b.Center.X - w / 2, b.Center.Y - 12, w, 24), Color.White);
        }

        if (_deathLevel != level) { _deaths.Clear(); _deathLevel = level; }
        foreach (var e in level.Enemies)
        {
            int frame = (int)(t * 12) % 5; // Rennen 0-4
            if (e.IsDead)
            {
                if (!_deaths.TryGetValue(e, out double start)) _deaths[e] = start = t;
                frame = 5 + (int)((t - start) * 10); // Tod 5-10, danach weg
                if (frame > 10) continue;
            }
            // Hufe 2 px ins Gras, weicher Schatten direkt darunter; Sheet schaut nach rechts
            var b = e.Bounds;
            _spriteBatch.Draw(_shadow, new Rectangle(b.Center.X - 30, b.Bottom - 6, 60, 12), Color.White * 0.8f);
            var dest = new Rectangle(b.Center.X - 29, b.Bottom + 2 - 49, 58, 49);
            _spriteBatch.Draw(_boar, dest, new Rectangle(frame * BoarW, 0, BoarW, BoarH), Color.White, 0f, Vector2.Zero,
                e.FacingRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0f);
        }

        // Spieler blinkt, solange er unverwundbar ist
        bool blink = physics.IsInvulnerable && (int)(gameTime.TotalGameTime.TotalMilliseconds / 100) % 2 == 0;
        if (!blink)
        {
            var pos = physics.PlayerPosition;
            int frame = KnightFrame(physics.State, physics.PlayerVelocity.X, physics.MoveSpeed, t);
            // 2/3 Originalgröße, Füße auf der Hitbox-Unterkante
            var dest = new Rectangle((int)pos.X - 25, (int)(pos.Y + level.PlayerSize.Y / 2f) - 64, 49, 64);
            var src = new Rectangle(frame % KnightCols * KnightW, frame / KnightCols * KnightH, KnightW, KnightH);
            _spriteBatch.Draw(_knight, dest, src, physics.IsDead ? Color.Gray : Color.White, 0f, Vector2.Zero,
                physics.FacingRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0f);
        }

        if (_showDebug) _debugDrawer.Draw(_spriteBatch, physics.World);
        _spriteBatch.End();
    }

    /// <summary>Frame im Knight-Sheet: Laufen 0-11, Springen 12-36 (Stehen 32-36), Gehen 37-61.
    /// Langsam (Analogstick) wird gegangen, schnell gelaufen.</summary>
    public static int KnightFrame(PlayerState state, float speedX, float moveSpeed, double t) => state switch
    {
        PlayerState.Jump => 20,
        PlayerState.Fall => 24,
        PlayerState.Run when MathF.Abs(speedX) >= moveSpeed * 0.6f => (int)(t * 20) % 12,
        PlayerState.Run => 37 + (int)(t * 25) % 25,
        _ => 32 + (int)(t * 6) % 5,
    };

    /// <summary>Hintergrund mit Parallaxe; gespiegelte Wiederholung, damit keine Naht sichtbar ist.</summary>
    private void DrawBackground()
    {
        var view = GraphicsDevice.Viewport;
        int w = view.Height * _background.Width / _background.Height;
        int offset = (int)(_cameraX * 0.3f);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        for (int i = offset / w; i * w - offset < view.Width; i++)
            _spriteBatch.Draw(_background, new Rectangle(i * w - offset, 0, w, view.Height), null, Color.White, 0f, Vector2.Zero,
                i % 2 == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        _spriteBatch.End();
    }

    /// <summary>Boden/Block: Grasstreifen oben, darunter die Erde senkrecht wiederholt (nahtlos, Dirt.png).
    /// Waagrecht an der Weltposition verankert, damit Nachbarblöcke (Stufen) ohne Bruch aneinanderpassen.</summary>
    private void DrawBlock(Rectangle r)
    {
        int dirtTop = r.Top - GrassSurface + _grass.Height;
        if (r.Bottom > dirtTop)
            _spriteBatch.Draw(_dirt, new Rectangle(r.Left, dirtTop, r.Width, r.Bottom - dirtTop),
                new Rectangle(r.Left, 0, r.Width, r.Bottom - dirtTop), Color.White);
        int h = Math.Min(_grass.Height, GrassSurface + r.Height);
        _spriteBatch.Draw(_grass, new Rectangle(r.Left, r.Top - GrassSurface, r.Width, h), new Rectangle(r.Left, 0, r.Width, h), Color.White);
    }

    /// <summary>Schwebende Plattform: Insel auf Breite gestreckt, Erdzapfen hängen unten heraus.</summary>
    private void DrawLedge(Rectangle r)
    {
        const float scale = 0.5f;
        _spriteBatch.Draw(_island, new Rectangle(r.Left - 8, r.Top - (int)(IslandSurface * scale), r.Width + 16,
            (int)(_island.Height * scale)), Color.White);
    }

    /// <summary>Leben, Münzen, Level und Zeit als Text auf schwarzem Balken (nicht nur über Farbe, Pflichtenheft 3.4.2).</summary>
    private void DrawHud()
    {
        var level = _game.Level;
        var p = level.Physics;
        string hud = $"Leben: {p.Lives}/{p.MaxLives}    Münzen: {p.Coins}/{level.Coins.Count}    Level {_game.LevelIndex + 1}/{GameJumpAble.Levels.Length}";
        if (_game.TimeLimitOn)
        {
            int s = (int)MathF.Ceiling(_game.TimeLeft);
            hud += $"    Zeit: {s / 60}:{s % 60:00}";
        }

        _spriteBatch.Begin();
        Fill(new Rectangle(0, 0, GraphicsDevice.Viewport.Width, 52), Palette.Background);
        _spriteBatch.DrawString(_font, hud, new Vector2(16, 8), Palette.Text);
        _spriteBatch.End();
    }

    private void DrawMenu(Menu menu)
    {
        var view = GraphicsDevice.Viewport.Bounds;
        int notice = _game.Notice != null ? 1 : 0;
        int lineH = Math.Min(60, (view.Height - 230) / (menu.Items.Count + notice)); // lange Menüs passen noch ins Bild
        int height = 140 + (menu.Items.Count + notice) * lineH + 70;
        var panel = new Rectangle(view.Center.X - 520, view.Center.Y - height / 2, 1040, height);
        Fill(panel, Palette.Background);
        Outline(panel, Palette.Text, 2);

        int y = panel.Top + 30;
        Centered(menu.Title, y, Palette.Text, 1.4f);
        y += 100;
        if (_game.Notice != null)
        {
            Centered(_game.Notice, y, Palette.Hint, 1f);
            y += lineH;
        }

        for (int i = 0; i < menu.Items.Count; i++)
        {
            bool focused = i == menu.Focus;
            string label = menu.Items[i].Label();
            if (focused)
            {
                // Fokusring + Pfeile: Fokus ist nicht nur an der Farbe erkennbar
                var size = _font.MeasureString(label);
                Outline(new Rectangle(view.Center.X - (int)size.X / 2 - 40, y - 6, (int)size.X + 80, (int)size.Y + 12), Palette.Focus, 4);
                label = "> " + label + " <";
            }
            Centered(label, y, focused ? Palette.Focus : Palette.Text, 1f);
            y += lineH;
        }

        Centered("Pfeiltasten: Auswählen   Enter: Bestätigen   Esc: Zurück", panel.Bottom - 50, Palette.Hint, 0.75f);
    }

    private void Centered(string text, int y, Color color, float scale)
    {
        var size = _font.MeasureString(text) * scale;
        _spriteBatch.DrawString(_font, text, new Vector2(MathF.Round(GraphicsDevice.Viewport.Width / 2f - size.X / 2f), y),
            color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    private void Fill(Rectangle r, Color color) => _spriteBatch.Draw(_pixel, r, color);

    private void Outline(Rectangle r, Color color, int t)
    {
        Fill(new Rectangle(r.Left, r.Top, r.Width, t), color);
        Fill(new Rectangle(r.Left, r.Bottom - t, r.Width, t), color);
        Fill(new Rectangle(r.Left, r.Top, t, r.Height), color);
        Fill(new Rectangle(r.Right - t, r.Top, t, r.Height), color);
    }
}
