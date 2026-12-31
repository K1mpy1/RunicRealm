using UnityEngine;

namespace RunicRealm
{
    /// <summary>Outline of a mob's body, so different kinds of mobs are told apart by shape, not only by color.</summary>
    public enum BodyShape
    {
        Octagon, // ordinary mobs and characters
        Star,    // bosses
        Square, // shooters
        Hex,    // mages
        Diamond, // dashing mobs
    }

    /// <summary>
    /// Sprites of the battle, drawn in code like the menu shapes in UiKit. All are exactly 1 unit wide and white
    /// (or gray), so SpriteRenderer.color tints them. To use real art later, replace the sprites here.
    /// </summary>
    public static class VfxSprites
    {
        /// <summary>Material of the player's glows, lines, trails and particles.</summary>
        public static Material LineMaterial => VfxMaterials.Rune;

        public static Sprite Glow => Alpha("vfx-glow", 128, (p, px) => Mathf.Pow(Mathf.Clamp01(1f - p.magnitude), 2f));

        /// <summary>Radius of the line inside the Ring sprite, part of the sprite's half size.</summary>
        public const float RingLine = 0.9f;

        public static Sprite Ring => Alpha("vfx-ring", 256, (p, px) =>
        {
            float d = Mathf.Abs(p.magnitude - RingLine);
            return Mathf.Max(Cover(d - 0.025f, px), 0.45f * Mathf.Pow(Mathf.Clamp01(1f - d / 0.1f), 2f));
        });

        /// <summary>A spark: bright in the middle, pointed at both ends of X.</summary>
        public static Sprite Spark => Alpha("vfx-spark", 64, (p, px) =>
            Mathf.Clamp01(1f - Mathf.Abs(p.x)) * Mathf.Clamp01(1f - Mathf.Abs(p.y) / Mathf.Max(0.02f, 0.4f * (1f - Mathf.Abs(p.x)))));

        public static Sprite Shadow => Alpha("vfx-shadow", 64, (p, px) =>
            Mathf.SmoothStep(0f, 1f, 1.4f * (1f - new Vector2(p.x, p.y * 1.5f).magnitude)));

        /// <summary>Soft filled disc of an aura: almost clear in the middle, denser at the edge.</summary>
        public static Sprite AuraDisc => Alpha("vfx-aura", 256, (p, px) =>
            Cover(p.magnitude - 0.99f, px) * (0.3f + 0.7f * Mathf.Pow(Mathf.Clamp01(p.magnitude), 4f)));

        /// <summary>A drawn magic circle: two rings and signs between them.</summary>
        public static Sprite MagicCircle => Alpha("vfx-magic-circle", 512, (p, px) =>
        {
            float r = p.magnitude;
            float shape = Mathf.Max(Cover(Mathf.Abs(r - 0.97f) - 0.008f, px), Cover(Mathf.Abs(r - 0.84f) - 0.005f, px));
            const int signs = 12;
            float step = 360f / signs, angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 360f;
            int index = Mathf.FloorToInt(angle / step) % signs;
            float local = (Mathf.Repeat(angle, step) - step / 2f) * Mathf.Deg2Rad * r; // along the ring
            float height = r - 0.905f;
            // Three simple signs repeat around the circle: a stroke, a slash, a diamond
            float sign = index % 3 == 0 ? Box(new Vector2(local, height), 0.007f, 0.035f)
                : index % 3 == 1 ? Mathf.Max(Mathf.Abs(local - height) * 0.7f - 0.007f, Mathf.Abs(height) - 0.035f)
                : Mathf.Abs((Mathf.Abs(local) + Mathf.Abs(height)) * 0.7f - 0.022f) - 0.006f;
            // Slightly faded in places
            float worn = Mathf.Lerp(0.6f, 0.95f, Mathf.Clamp01((Mathf.PerlinNoise(p.x * 3.1f + 5f, p.y * 3.1f + 8f) - 0.25f) * 2.2f));
            return Mathf.Max(shape, Cover(sign, px)) * worn;
        });

        /// <summary>Half width of the barrier arc below, degrees.</summary>
        public const float BarrierHalfArc = 42f;

        /// <summary>A shield: an arc of the unit circle around +X, bright outside and fading inward and to the ends.</summary>
        public static Sprite Barrier => Alpha("vfx-barrier", 256, (p, px) =>
        {
            float r = p.magnitude, angle = Mathf.Abs(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg);
            float ends = Mathf.SmoothStep(0f, 1f, (BarrierHalfArc - angle) / 12f);
            float line = Cover(Mathf.Abs(r - 0.95f) - 0.022f, px);
            float body = r < 0.95f ? 0.55f * Mathf.Pow(Mathf.Clamp01((r - 0.62f) / 0.33f), 2f) : 0f;
            return ends * Mathf.Max(line, body);
        });

        /// <summary>An angular piece of stone.</summary>
        public static Sprite Stone => SpriteFactory.Make("vfx-stone", 64, 64f, (p, px) =>
        {
            float angle = Mathf.Atan2(p.y, p.x);
            float edge = 0.78f + 0.1f * Mathf.Cos(angle * 3f + 0.7f) + 0.07f * Mathf.Cos(angle * 5f);
            float light = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(0.5f + p.y * 0.6f - p.x * 0.25f));
            if (p.magnitude > edge - 0.16f) light *= 0.55f;
            return Gray(light, Cover(p.magnitude - edge, px));
        });

        /// <summary>A solid diamond crystal with a soft halo around it.</summary>
        public static Sprite Crystal => Alpha("vfx-crystal", 64, (p, px) =>
            Mathf.Max(Cover((Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.62f) * 0.7f, px), 0.7f * Mathf.Pow(Mathf.Clamp01(1.25f * (1f - p.magnitude)), 2f)));

        /// <summary>Dark edges of the screen.</summary>
        public static Sprite Vignette => Alpha("vfx-vignette", 128, (p, px) => Mathf.SmoothStep(0f, 1f, (p.magnitude - 0.75f) / 0.7f));

        /// <summary>Dark at the top edge, clear at the bottom.</summary>
        public static Sprite EdgeShade => Alpha("vfx-edge-shade", 64, (p, px) => Mathf.Pow((p.y + 1f) * 0.5f, 2f));

        /// <summary>
        /// A faceted figure: flat beveled sides lit from the top left, a flat top with a thin carved line, a few chips
        /// on the edge. No texture on purpose: the look is dark but stylized. Gray, so the color of the mob or the character tints it.
        /// </summary>
        public static Sprite Body(BodyShape shape) => SpriteFactory.Make("vfx-body-" + shape, 192, 192f, (p, px) =>
        {
            float edge = EdgeOf(shape, Mathf.Atan2(p.y, p.x));
            float chips = 0.22f * Mathf.Max(0f, Mathf.PerlinNoise(p.x * 3f + 41f, p.y * 3f + 15f) - 0.62f);
            float distance = p.magnitude - edge + chips;

            // Slope of the surface toward the light: the same on a whole side, so every side is one flat tone
            const float step = 0.012f;
            float slope = (BodyHeight(shape, p) - BodyHeight(shape, p + new Vector2(-0.6f, 0.8f) * step)) / step;
            float light = 0.74f + Mathf.Clamp(slope * 0.085f, -0.34f, 0.26f);

            float line = Mathf.Abs(1f - p.magnitude / edge - 0.4f) * edge;
            light *= Mathf.Lerp(0.62f, 1f, Mathf.Clamp01((line - 0.008f) / 0.012f));
            return Gray(Mathf.Clamp01(light), Cover(distance, px));
        });

        /// <summary>Height of a figure: rises from the edge along flat sides to a flat top.</summary>
        private static float BodyHeight(BodyShape shape, Vector2 p) =>
            Mathf.Clamp01((1f - p.magnitude / EdgeOf(shape, Mathf.Atan2(p.y, p.x))) / 0.28f);

        private static float EdgeOf(BodyShape shape, float angle)
        {
            switch (shape)
            {
                // Two squares laid over each other
                case BodyShape.Star: return Mathf.Max(Polygon(angle, 4, 0f, 0.68f), Polygon(angle, 4, 45f, 0.68f));
                case BodyShape.Square: return Polygon(angle, 4, 45f, 0.8f);
                case BodyShape.Hex: return Polygon(angle, 6, 0f, 0.84f);
                case BodyShape.Diamond: return Polygon(angle, 4, 0f, 0.69f);
                default: return Polygon(angle, 8, 22.5f, 0.92f);
            }
        }

        /// <summary>Distance from the center to the edge of a regular polygon in this direction.</summary>
        /// <param name="corner">Direction of one of its corners, degrees.</param>
        /// <param name="side">Distance from the center to a side.</param>
        private static float Polygon(float angle, int corners, float corner, float side)
        {
            float half = Mathf.PI / corners;
            return side / Mathf.Cos(Mathf.Repeat(angle - corner * Mathf.Deg2Rad, half * 2f) - half);
        }

        /// <summary>Side of the ground texture in units.</summary>
        public const float GroundTileUnits = 10f;

        /// <summary>Stone slabs with seams and a few worn signs; repeats without visible edges.</summary>
        public static Sprite Ground => SpriteFactory.Make("vfx-ground", 512, 512f / GroundTileUnits, (p, px) =>
        {
            // 4 columns × 4 rows of slabs, 2.5 units each; every second row is shifted by half a slab
            const int count = 4;
            const float side = GroundTileUnits / count;
            Vector2 uv = (p + Vector2.one) * 0.5f;
            int row = Mathf.FloorToInt(uv.y * count);
            float x = uv.x * count + (row % 2 == 0 ? 0f : 0.5f);
            int column = Mathf.FloorToInt(x) % count;
            var inside = new Vector2(Mathf.Repeat(x, 1f), Mathf.Repeat(uv.y * count, 1f)) * side; // units from the slab's corner
            float edge = Mathf.Min(Mathf.Min(inside.x, side - inside.x), Mathf.Min(inside.y, side - inside.y));

            float random = Mathf.Repeat(Mathf.Sin(row * 12.99f + column * 78.23f + 1.7f) * 4375.85f, 1f);
            float light = Mathf.Lerp(0.8f, 0.94f, random);
            light += (Mathf.PerlinNoise(uv.x * 37f, uv.y * 37f) - 0.5f) * 0.07f * Mathf.Clamp01(edge * 3f);
            light *= Mathf.Lerp(0.66f, 1f, Mathf.Clamp01((edge - 0.02f) / 0.07f)); // the seam
            if (random > 0.82f)
            {
                // A worn sign in the middle of a few slabs
                Vector2 c = inside - Vector2.one * (side / 2f);
                float diamond = Mathf.Abs((Mathf.Abs(c.x) + Mathf.Abs(c.y)) * 0.7f - 0.35f) - 0.025f;
                if (Mathf.Min(diamond, Box(c, 0.025f, 0.3f)) < 0f) light *= 0.86f;
            }
            return Gray(light, 1f);
        }, wrap: TextureWrapMode.Repeat);

        private static float Box(Vector2 p, float halfWidth, float halfHeight) =>
            Mathf.Max(Mathf.Abs(p.x) - halfWidth, Mathf.Abs(p.y) - halfHeight);

        private static float Cover(float distance, float pixel) => SpriteFactory.Cover(distance, pixel);
        private static Color Gray(float light, float alpha) => new Color(light, light, light, alpha);

        private static Sprite Alpha(string key, int size, System.Func<Vector2, float, float> alpha) =>
            SpriteFactory.Make(key, size, size, (p, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(p, px))));

        // ---------- Helpers ----------

        /// <summary>A child object with a sprite.</summary>
        public static SpriteRenderer Child(string name, Transform parent, Sprite sprite, Color color, int sortingOrder, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sharedMaterial = LineMaterial;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>Gives a flying object a glow and a fading tail of its color.</summary>
        /// <param name="danger">An enemy bullet: brighter than everything else.</param>
        public static void DressProjectile(GameObject projectile, Color color, float tailSeconds, bool danger = false)
        {
            Material material = danger ? VfxMaterials.Danger : LineMaterial;
            float width = projectile.transform.lossyScale.x;
            int order = 8;
            if (projectile.TryGetComponent(out SpriteRenderer body))
            {
                body.sharedMaterial = material;
                body.sprite = Crystal; // a solid bright core: bullets must be seen first
                body.color = Color.Lerp(color, Color.white, danger ? 0.45f : 0.2f);
                order = body.sortingOrder;
            }
            Child("Glow", projectile.transform, Glow, WithAlpha(color, danger ? 0.8f : 0.35f), order - 1, danger ? 3.4f : 2.6f).sharedMaterial = material;

            var tail = projectile.AddComponent<TrailRenderer>();
            tail.sharedMaterial = material;
            tail.time = tailSeconds;
            tail.startWidth = width * 0.8f;
            tail.endWidth = 0f;
            tail.startColor = WithAlpha(color, 0.65f);
            tail.endColor = WithAlpha(color, 0f);
            tail.sortingOrder = order - 1;
            tail.minVertexDistance = 0.1f;
        }

        public static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
