using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace JumpAble.Background
{
    public class BackgroundLayer
    {
        private Texture2D texture;

        public BackgroundLayer(Texture2D texture)
        {
            this.texture = texture;
        }

        public void Draw(SpriteBatch spriteBatch, Rectangle screen)
        {
            spriteBatch.Draw(
                texture,
                screen,
                Color.White
            );
        }
    }
}