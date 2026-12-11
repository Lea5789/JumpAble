using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace JumpAble.GameObjects
{
    public class Platform
    {
        public Rectangle Bounds { get; private set; }

        private Texture2D pixel;

        private static readonly Color DirtColor =
            new Color(111, 65, 39);

        private static readonly Color GrassColor =
            new Color(91, 150, 55);

        private static readonly Color GrassTopColor =
            new Color(132, 190, 65);

        public Platform(
            Texture2D pixel,
            Rectangle bounds)
        {
            this.pixel = pixel;
            Bounds = bounds;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // Erde
            spriteBatch.Draw(
                pixel,
                Bounds,
                DirtColor
            );

            // Grüne Grasoberfläche
            Rectangle grass = new Rectangle(
                Bounds.X,
                Bounds.Y,
                Bounds.Width,
                12
            );

            spriteBatch.Draw(
                pixel,
                grass,
                GrassColor
            );

            // Heller oberer Grassaum
            Rectangle grassTop = new Rectangle(
                Bounds.X,
                Bounds.Y,
                Bounds.Width,
                4
            );

            spriteBatch.Draw(
                pixel,
                grassTop,
                GrassTopColor
            );
        }
    }
}