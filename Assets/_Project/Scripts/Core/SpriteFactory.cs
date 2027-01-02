using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Draws sprites in code (shapes from a formula) and keeps each one, so it is drawn only once.
    /// Used by UiKit (menus) and VfxSprites (battle) until there is real art.
    /// </summary>
    public static class SpriteFactory
    {
        // How a pixel shape was drawn, to draw it again at another size
        private class Recipe
        {
            public string key;
            public float worldWidth;
            public Func<Vector2, float, Color> paint;
        }

        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<Sprite, Recipe> recipes = new Dictionary<Sprite, Recipe>();

        /// <param name="paint">(point with coordinates −1..1, size of one pixel) → color.</param>
        /// <param name="pixelArt">True = the pixels stay sharp squares when the sprite is enlarged.</param>
        /// <param name="pixelsPerUnit">Equal to size = the sprite is exactly 1 unit wide in the world.</param>
        public static Sprite Make(string key, int size, float pixelsPerUnit, Func<Vector2, float, Color> paint,
            float border = 0f, TextureWrapMode wrap = TextureWrapMode.Clamp, bool pixelArt = false)
        {
            // "!= null" also skips sprites destroyed since the last Play (statics survive it when domain reload is off)
            if (sprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var pixels = new Color32[size * size];
            float pixel = 2f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = paint(new Vector2((x + 0.5f) * pixel - 1f, (y + 0.5f) * pixel - 1f), pixel);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, !pixelArt)
            {
                name = key,
                wrapMode = wrap,
                filterMode = pixelArt ? FilterMode.Point : FilterMode.Bilinear,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, pixelsPerUnit, 0,
                SpriteMeshType.FullRect, Vector4.one * border);
            sprite.name = key;
            sprites[key] = sprite;
            if (pixelArt && border <= 0f) recipes[sprite] = new Recipe { key = key, worldWidth = size / pixelsPerUnit, paint = paint };
            return sprite;
        }

        /// <summary>
        /// Number of pixels for a shape about this many pixels wide; 0 = it is not a pixel shape that can be drawn again.
        /// Always even: so straight lines in the middle stay symmetrical, and a sign and the frame around it have the same center.
        /// </summary>
        public static int PixelsFor(Sprite sprite, float width) =>
            recipes.ContainsKey(sprite) ? Mathf.Max(4, Mathf.RoundToInt(width / 2f) * 2) : 0;

        /// <summary>The same pixel shape drawn with another number of pixels. Smooth shapes, sliced ones and ready pictures come back unchanged.</summary>
        public static Sprite AtSize(Sprite sprite, int size)
        {
            if (!recipes.TryGetValue(sprite, out Recipe recipe) || sprite.texture.width == size) return sprite;
            return Make(recipe.key + "@" + size, size, size / recipe.worldWidth, recipe.paint, pixelArt: true);
        }

        /// <summary>Distance to the edge → opacity, with a one pixel wide smooth edge.</summary>
        public static float Cover(float distance, float pixel) => Mathf.Clamp01(0.5f - distance / pixel);
    }
}
