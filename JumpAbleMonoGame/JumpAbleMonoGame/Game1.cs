
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace JumpAbleMonoGame;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    private Texture2D _background;
    private Texture2D _playerTexture;
    private Texture2D _muenze;
    
    private Texture2D _enemyTexture;
    private Vector2 _enemyPosition;
    
    // Wildschwein-Animation
    private int _enemyFrame = 0;
    private float _enemyAnimationTimer = 0f;
    private float _enemyFrameDuration = 0.2f;

    private const int EnemyFrameWidth = 80;
    private const int EnemyFrameHeight = 80;
    
    // Bewegung des Wildschweins
    private float _enemySpeed = 45f;
    private int _enemyDirection = 1;

// Grenzen der Plattform
    private float _enemyMinX = 232f;
    private float _enemyMaxX = 282f;

    // 1x1 Pixel für selbst gezeichnete Plattformen
    private Texture2D _pixel;

    // Plattformen speichern
    private List<Rectangle> _platforms;
    
    private Vector2 _playerPosition;

    private const int PlayerWidth = 40;
    private const int PlayerHeight = 50;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // Fenstergröße
        _graphics.PreferredBackBufferWidth = 800;
        _graphics.PreferredBackBufferHeight = 480;
    }

    protected override void Initialize()
    {
        _platforms = new List<Rectangle>
        {
           // new Rectangle(0, 400, 180, 30),
            new Rectangle(230, 340, 130, 30),
            new Rectangle(410, 280, 150, 30),
            //new Rectangle(610, 340, 130, 30),
            //new Rectangle(760, 260, 120, 30)
        };

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        // Hintergrund laden
        _background = Content.Load<Texture2D>("Backgroundszwei");

        // Münze laden
        _muenze = Content.Load<Texture2D>("muenze");

        // 1x1 Pixel erstellen
        _pixel = new Texture2D(GraphicsDevice, 1, 1);

        _pixel.SetData(new[] { Color.White });
        _playerTexture = Content.Load<Texture2D>("spieler");

        // Startposition des Charakters
        _playerPosition = new Vector2(50, 330);
        
        _enemyTexture = Content.Load<Texture2D>("wildschwein_spritesheet_transparent");

        _enemyPosition = new Vector2(300, 280);
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            Keyboard.GetState().IsKeyDown(Keys.Escape))
        {
            Exit();
        }
        // Idle-Animation des Wildschweins
        _enemyAnimationTimer +=
            (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (_enemyAnimationTimer >= _enemyFrameDuration)
        {
            _enemyAnimationTimer = 0f;

            _enemyFrame++;

            if (_enemyFrame >= 4)
            {
                _enemyFrame = 0;
            }
        }
        // Wildschwein bewegt sich
        float deltaTime =
            (float)gameTime.ElapsedGameTime.TotalSeconds;

        _enemyPosition.X +=
            _enemySpeed * _enemyDirection * deltaTime;

// Am rechten Rand umdrehen
        if (_enemyPosition.X >= _enemyMaxX)
        {
            _enemyPosition.X = _enemyMaxX;
            _enemyDirection = -1;
        }

// Am linken Rand umdrehen
        if (_enemyPosition.X <= _enemyMinX)
        {
            _enemyPosition.X = _enemyMinX;
            _enemyDirection = 1;
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp
        );

        // 1. Hintergrund zeichnen
        _spriteBatch.Draw(
            _background,
            new Rectangle(0, 0, 800, 480),
            Color.White
        );

        // 2. Plattformen zeichnen
        foreach (Rectangle platform in _platforms)
        {
            // Erde
            _spriteBatch.Draw(
                _pixel,
                platform,
                new Color(111, 65, 39)
            );

            // Gras
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(
                    platform.X,
                    platform.Y,
                    platform.Width,
                    12
                ),
                new Color(91, 150, 55)
            );

            // Heller Grassaum
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(
                    platform.X,
                    platform.Y,
                    platform.Width,
                    4
                ),
                new Color(132, 190, 65)
            );
            _spriteBatch.Draw(
                _playerTexture,
                new Rectangle(
                    (int)_playerPosition.X,
                    (int)_playerPosition.Y,
                    150,
                    150
                ),
                Color.White
            );
            _playerPosition = new Vector2(50, 330);
        }
        Rectangle sourceRectangle = new Rectangle(
            70 + (_enemyFrame * EnemyFrameWidth),
            225,
            EnemyFrameWidth,
            EnemyFrameHeight
        );

        Rectangle destinationRectangle = new Rectangle(
            (int)_enemyPosition.X,
            (int)_enemyPosition.Y,
            80,
            80
        );

        _spriteBatch.Draw(
            _enemyTexture,
            destinationRectangle,
            sourceRectangle,
            Color.White
        );

        // 3. Münze zeichnen
        _spriteBatch.Draw(
            _muenze,
            new Rectangle(180, 350, 32, 32),
            Color.White
        );

        _spriteBatch.End();

        base.Draw(gameTime);
    }
}
