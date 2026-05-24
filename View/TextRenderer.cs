using System;
using System.Collections.Generic;
using System.IO;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CatMergeRowPaw.View
{
    /// <summary>Кроссплатформенный рендер текста (TTF + FontStashSharp, без System.Drawing).</summary>
    public sealed class TextRenderer : IDisposable
    {
        private readonly GraphicsDevice _graphicsDevice;
        private readonly SpriteBatch _spriteBatch;
        private readonly FontSystem _fontSystem;
        private readonly Dictionary<string, Texture2D> _cache = new();

        public TextRenderer(GraphicsDevice graphicsDevice)
        {
            _graphicsDevice = graphicsDevice;
            _spriteBatch = new SpriteBatch(graphicsDevice);
            _fontSystem = new FontSystem();
            _fontSystem.AddFont(LoadFontBytes());
        }

        public Texture2D GetTextTexture(string text, Color color) => GetTextTexture(text, color, 26f);

        public Texture2D GetTextTexture(string text, Color color, float size)
        {
            var key = text + "|" + color.PackedValue + "|" + size;
            if (_cache.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var texture = CreateTextTexture(text, color, size);
            _cache[key] = texture;
            return texture;
        }

        public void Dispose()
        {
            foreach (var texture in _cache.Values)
            {
                texture.Dispose();
            }

            _cache.Clear();
            _spriteBatch.Dispose();
        }

        private Texture2D CreateTextTexture(string text, Color color, float size)
        {
            var font = _fontSystem.GetFont(size);
            var bounds = font.MeasureString(text);
            var width = Math.Max(1, (int)Math.Ceiling(bounds.X));
            var height = Math.Max(1, (int)Math.Ceiling(bounds.Y));

            var target = new RenderTarget2D(
                _graphicsDevice,
                width,
                height,
                false,
                SurfaceFormat.Color,
                DepthFormat.None);

            var previousTarget = _graphicsDevice.GetRenderTargets();
            _graphicsDevice.SetRenderTarget(target);
            _graphicsDevice.Clear(Color.Transparent);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            _spriteBatch.DrawString(font, text, Vector2.Zero, color);
            _spriteBatch.End();
            if (previousTarget.Length > 0)
            {
                _graphicsDevice.SetRenderTarget(previousTarget[0].RenderTarget as RenderTarget2D);
            }
            else
            {
                _graphicsDevice.SetRenderTarget(null);
            }

            return target;
        }

        private static byte[] LoadFontBytes()
        {
            var fontPath = Path.Combine(AppContext.BaseDirectory, "Content", "Fonts", "NotoSans-Regular.ttf");
            if (!File.Exists(fontPath))
            {
                throw new FileNotFoundException(
                    "Font file not found. Expected Content/Fonts/NotoSans-Regular.ttf next to the game executable.",
                    fontPath);
            }

            return File.ReadAllBytes(fontPath);
        }
    }
}
