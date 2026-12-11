using System;
using JumpAbleMonoGame.Levels;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MyGame.Physics;

namespace JumpAbleMonoGame;

/// <summary>
/// Spielt <see cref="Level1"/>. Gezeichnet wird vorläufig mit farbigen Rechtecken, bis die Grafiken kommen.
/// Steuerung: A/D oder Pfeile laufen, Leertaste/W/Pfeil hoch springen, R Neustart, F1 Physik-Umrisse, Esc Beenden.
/// </summary>
public class Game1 : Game // for testing while developing
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;
    private PhysicsDebugDrawer _debugDrawer;
    private bool _showDebug;

    private Level _level;
    private PlatformerPhysics _physics => _level.Physics;
    private float _cameraX;

    private KeyboardState _previousKeys;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();
        LoadLevel();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _debugDrawer = new PhysicsDebugDrawer(GraphicsDevice);
    }

    /// <summary>Startet das Level neu (auch nach Game Over).</summary>
    private void LoadLevel()
    {
        _level = new Level1();
        _cameraX = 0f;
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();
        var pad = GamePad.GetState(PlayerIndex.One);
        if (pad.Buttons.Back == ButtonState.Pressed || keys.IsKeyDown(Keys.Escape))
            Exit();

        if (Pressed(keys, Keys.R)) LoadLevel();
        if (Pressed(keys, Keys.F1)) _showDebug = !_showDebug;

        float move = 0f;
        if (keys.IsKeyDown(Keys.A) || keys.IsKeyDown(Keys.Left)) move -= 1f;
        if (keys.IsKeyDown(Keys.D) || keys.IsKeyDown(Keys.Right)) move += 1f;
        _physics.MoveInput = move;
        if (Pressed(keys, Keys.Space) || Pressed(keys, Keys.W) || Pressed(keys, Keys.Up))
            _physics.Jump();

        _physics.Update(gameTime);

        // Kamera folgt dem Spieler horizontal
        float viewW = GraphicsDevice.Viewport.Width;
        _cameraX = MathHelper.Clamp(_physics.PlayerPosition.X - viewW / 2f, 0f, Math.Max(0f, _level.Width - viewW));

        Window.Title = _physics.IsLevelComplete ? "JumpAble - Geschafft! (R = Neustart)"
            : _physics.IsDead ? "JumpAble - Game Over (R = Neustart)"
            : $"JumpAble - Leben: {_physics.Lives}  Münzen: {_physics.Coins}/{_level.Coins.Count}";

        _previousKeys = keys;
        base.Update(gameTime);
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _previousKeys.IsKeyUp(key);

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        var camera = Matrix.CreateTranslation(-MathF.Round(_cameraX), 0f, 0f);
        _spriteBatch.Begin(transformMatrix: camera, samplerState: SamplerState.PointClamp);

        foreach (var p in _level.Platforms) Fill(p.Bounds, Color.SaddleBrown);
        foreach (var h in _level.Hazards) Fill(h, Color.DarkRed);
        Fill(_level.Goal, Color.Gold * 0.7f);
        foreach (var c in _level.Coins)
            if (!c.IsCollected) Fill(c.Bounds, Color.Yellow);
        foreach (var e in _level.Enemies)
        {
            if (e.IsDead) continue;
            Fill(e.Bounds, new Color(85, 55, 35));
            // Schnauze zeigt die Laufrichtung
            var b = e.Bounds;
            Fill(new Rectangle(e.FacingRight ? b.Right - 8 : b.Left, b.Top + 8, 8, 10), Color.Pink);
        }

        // Spieler blinkt, solange er unverwundbar ist
        bool blink = _physics.IsInvulnerable && (int)(gameTime.TotalGameTime.TotalMilliseconds / 100) % 2 == 0;
        if (!blink)
        {
            var pos = _physics.PlayerPosition;
            var player = new Rectangle((int)(pos.X - _level.PlayerSize.X / 2f), (int)(pos.Y - _level.PlayerSize.Y / 2f),
                (int)_level.PlayerSize.X, (int)_level.PlayerSize.Y);
            Fill(player, _physics.IsDead ? Color.Gray : Color.LimeGreen);
            Fill(new Rectangle(_physics.FacingRight ? player.Right - 10 : player.Left + 4, player.Top + 10, 6, 6), Color.Black);
        }

        if (_showDebug) _debugDrawer.Draw(_spriteBatch, _physics.World);
        _spriteBatch.End();

        // HUD (ohne Font): rote Kästchen = Leben, gelbe = Münzen
        _spriteBatch.Begin();
        for (int i = 0; i < _physics.Lives; i++) Fill(new Rectangle(16 + i * 28, 16, 20, 20), Color.Red);
        for (int i = 0; i < _physics.Coins; i++) Fill(new Rectangle(16 + i * 20, 44, 12, 12), Color.Yellow);
        if (_physics.IsDead) Fill(GraphicsDevice.Viewport.Bounds, Color.Black * 0.5f);
        else if (_physics.IsLevelComplete) Fill(GraphicsDevice.Viewport.Bounds, Color.Gold * 0.3f);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void Fill(Rectangle r, Color color) => _spriteBatch.Draw(_pixel, r, color);
}
