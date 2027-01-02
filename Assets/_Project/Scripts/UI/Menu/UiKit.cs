using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// The look of the menus in one place: colors, shapes and factories for panels, texts and buttons.
    /// Shapes and rune glyphs are drawn in code (smooth white sprites, tinted by Image.color), so no art is needed yet;
    /// to use real art later, replace the sprites here.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Background = new Color(0.04f, 0.028f, 0.085f);
        public static readonly Color Panel = new Color(0.13f, 0.095f, 0.15f, 0.98f);
        public static readonly Color PanelLight = new Color(0.215f, 0.16f, 0.25f);
        public static readonly Color Primary = new Color(0.17f, 0.24f, 0.5f);
        public static readonly Color Outline = new Color(0.86f, 0.58f, 0.26f);
        public static readonly Color Accent = new Color(1f, 0.78f, 0.36f);
        public static readonly Color TextMain = new Color(0.99f, 0.95f, 0.84f);
        public static readonly Color TextMuted = new Color(0.72f, 0.66f, 0.76f);
        public static readonly Color Good = new Color(0.5f, 0.92f, 0.6f);
        public static readonly Color Bad = new Color(1f, 0.36f, 0.42f);
        /// <summary>A rune level that is not reached yet.</summary>
        public static readonly Color PipEmpty = new Color(0.36f, 0.29f, 0.4f);
        /// <summary>Violet of the gems in the frames.</summary>
        public static readonly Color Gem = new Color(0.62f, 0.4f, 1f);
        /// <summary>Paper of the charm cards and the ink on it.</summary>
        public static readonly Color Paper = new Color(0.98f, 0.89f, 0.7f);
        public static readonly Color PaperInk = new Color(0.33f, 0.17f, 0.12f);
        public static readonly Color GlyphDark = new Color(0f, 0f, 0f, 0.6f);
        /// <summary>Darkens the game behind a window.</summary>
        public static readonly Color Dim = new Color(0.03f, 0.018f, 0.06f, 0.86f);

        /// <summary>The bright color of a rune, a mob or a character as it looks in the menus: a little softer, so it does not outshine the text.</summary>
        public static Color Soft(Color color)
        {
            float gray = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
            Color soft = Color.Lerp(color, new Color(gray, gray, gray), 0.08f) * 0.95f;
            soft.a = color.a;
            return soft;
        }

        private static Font font, boldFont, titleFont;

        /// <summary>Texts, numbers and buttons. The fonts are in Assets/_Project/Resources/Fonts; to change one, put another file there and its name here.</summary>
        public static Font Font => font != null ? font : font = Resources.Load<Font>("Fonts/MPLUSRounded1c-Medium");

        /// <summary>A separate bold file: FontStyle.Bold and the b tag only smear the regular letters, so they are not used.</summary>
        public static Font BoldFont => boldFont != null ? boldFont : boldFont = Resources.Load<Font>("Fonts/MPLUSRounded1c-Bold");

        /// <summary>Pixel font of the big headings. Not for small texts and numbers: its 2 looks like 8 and its 5 like S.</summary>
        public static Font TitleFont => titleFont != null ? titleFont : titleFont = Resources.Load<Font>("Fonts/PixelifySans");

        private const int TitleSize = 44; // bold labels of this size and bigger use TitleFont

        public static Color Of(ArtifactType type)
        {
            switch (type)
            {
                case ArtifactType.Agility: return Soft(new Color(0.36f, 0.78f, 0.5f));
                case ArtifactType.Survival: return Soft(new Color(0.88f, 0.38f, 0.4f));
                case ArtifactType.Magic: return Soft(new Color(0.62f, 0.45f, 0.95f));
                case ArtifactType.Efficiency: return Soft(new Color(0.92f, 0.68f, 0.28f));
                default: return TextMuted;
            }
        }

        public static Color Of(FloorTier tier)
        {
            switch (tier)
            {
                case FloorTier.Low: return Soft(new Color(0.45f, 0.5f, 1f));
                case FloorTier.High: return Soft(new Color(1f, 0.7f, 0.35f));
                default: return Soft(new Color(0.42f, 0.85f, 0.55f));
            }
        }

        public static Color Of(CharmType type)
        {
            switch (type)
            {
                case CharmType.Damage: return new Color(1f, 0.42f, 0.36f);
                case CharmType.Radius: return new Color(0.72f, 0.5f, 1f);
                case CharmType.Range: return new Color(0.4f, 0.75f, 1f);
                case CharmType.Cooldown: return new Color(1f, 0.8f, 0.36f);
                case CharmType.Projectiles: return new Color(1f, 0.45f, 0.85f);
                case CharmType.Lifesteal: return new Color(0.92f, 0.2f, 0.32f);
                default: return new Color(0.42f, 0.95f, 0.62f);
            }
        }

        public static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        // ---------- Shapes ----------

        // All of them are pixel art. One pixel is always 2 canvas units: PixelImage draws the shape again for the size of the
        // image. So no line in the formulas may be thinner than px, the size of one pixel

        private const int BoxSize = 40;        // pixels
        private const float BoxPixels = 50f;   // pixels per 100 canvas units: one pixel is 2 units
        private const float BoxBorder = 12f;   // the corners keep their size

        /// <summary>A panel with cut corners (sliced). Tinted by Image.color; the frame around it is BoxOutline.</summary>
        public static Sprite Box => SpriteFactory.Make("px-box", BoxSize, BoxPixels, (p, px) =>
        {
            Vector2Int c = FromCorner(p, BoxSize);
            int edge = Mathf.Min(c.x, c.y);
            // Darker right inside the frame, like a sunk panel
            return Gray(edge < 3 ? 0.72f : edge == 3 ? 0.85f : 1f, c.x + c.y < 3 ? 0f : 1f);
        }, BoxBorder, pixelArt: true);

        // The corner of a frame, from the outside to the middle: k = dark line, l = light, m = middle, d = shade
        private static readonly string[] frameCorner =
        {
            "  kkkkkkkkkk",
            " kllllllllll",
            "kldddddddddd",
            "kld         ",
            "kld  lm     ",
            "kld lmmd    ",
            "kld mmdd    ",
            "kld  dd     ",
            "kld         ",
            "kld         ",
            "kld         ",
            "kld         ",
        };

        /// <summary>A carved frame with a bead in every corner. Gray tones, so any metal can be made by the tint.</summary>
        public static Sprite BoxOutline => SpriteFactory.Make("px-frame", BoxSize, BoxPixels, (p, px) =>
        {
            Vector2Int c = FromCorner(p, BoxSize);
            char mark = frameCorner[Mathf.Min(c.y, 11)][Mathf.Min(c.x, 11)];
            bool shaded = p.y < 0f && c.y < c.x; // only the bottom side: the light falls from above
            switch (mark)
            {
                case 'k': return Gray(0.16f, 1f);
                case 'l': return Gray(shaded ? 0.7f : 1f, 1f);
                case 'm': return Gray(shaded ? 0.62f : 0.8f, 1f);
                case 'd': return Gray(0.55f, 1f);
                default: return Color.clear;
            }
        }, BoxBorder, pixelArt: true);

        /// <summary>Pixels to the nearest corner, along x and y.</summary>
        private static Vector2Int FromCorner(Vector2 p, int size)
        {
            int x = Mathf.FloorToInt((p.x + 1f) * 0.5f * size), y = Mathf.FloorToInt((p.y + 1f) * 0.5f * size);
            return new Vector2Int(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
        }

        public static Sprite Octagon => SpriteFactory.Make("px-octagon", 40, 100f, (p, px) => Facet(OctagonEdge(p, out Vector2 side), side, 0.13f), pixelArt: true);
        /// <summary>Rim of the rune and charm badges: thicker than OctagonOutline, with a dark line on the inside.</summary>
        private static Sprite BadgeRim => SpriteFactory.Make("px-badge-rim", 40, 100f, (p, px) =>
        {
            float edge = OctagonEdge(p, out Vector2 side);
            if (edge > 0f || edge < -Mathf.Max(0.13f, px)) return Color.clear;
            return Gray(edge < -0.08f ? 0.35f : 0.78f + 0.22f * Vector2.Dot(side, Light), 1f);
        }, pixelArt: true);
        public static Sprite OctagonOutline => SpriteFactory.Make("px-octagon-frame", 48, 100f, (p, px) =>
        {
            float edge = OctagonEdge(p, out Vector2 side);
            return Gray(0.78f + 0.22f * Vector2.Dot(side, Light), edge < 0f && edge > -Mathf.Max(0.06f, px) ? 1f : 0f);
        }, pixelArt: true);
        public static Sprite Glow => Shape("glow", 128, (p, px) => Mathf.Pow(Mathf.Clamp01(1f - p.magnitude), 2f));

        /// <summary>A cut gem: a diamond of four planes.</summary>
        public static Sprite GemShape => SpriteFactory.Make("px-gem", 16, 100f, (p, px) =>
        {
            float edge = Mathf.Abs(p.x) + Mathf.Abs(p.y);
            float light = edge > 0.8f ? 0.3f : p.y > 0f ? (p.x < 0f ? 1f : 0.8f) : p.x < 0f ? 0.65f : 0.5f;
            return Gray(light, edge < 1.02f ? 1f : 0f);
        }, pixelArt: true);

        /// <summary>The stone the runes are carved on: an octagon with chipped edges and a face of a few flat planes.</summary>
        public static Sprite Stone => SpriteFactory.Make("px-stone", 128, 100f, (p, px) =>
        {
            float edge = OctagonEdge(p, out Vector2 side) + Chip(p) * 0.045f;
            return edge < -0.09f ? Gray(Mathf.Lerp(0.72f, 0.86f, Planes(p * 1.6f)), 1f) : Facet(edge, side, 0.09f);
        }, pixelArt: true);

        /// <summary>A big drawn magic circle: rings, two triangles and strokes between the rings.</summary>
        public static Sprite MagicCircle => PixelShape("px-magic-circle", 320, (p, px) =>
        {
            float line = Mathf.Max(0.003f, px * 0.75f);
            float r = p.magnitude;
            float nearest = Mathf.Min(Mathf.Abs(r - 0.98f), Mathf.Min(Mathf.Abs(r - 0.83f), Mathf.Abs(r - 0.4f)));
            nearest = Mathf.Min(nearest, Mathf.Min(Mathf.Abs(Triangle(p) - 0.415f), Mathf.Abs(Triangle(-p) - 0.415f)));
            return line - nearest;
        });

        /// <summary>Like the distance from the center, but equal along the sides of a triangle.</summary>
        private static float Triangle(Vector2 p) => Mathf.Max(-p.y, Mathf.Abs(p.x) * 0.866f + p.y * 0.5f);

        /// <summary>Dark corners of the screen.</summary>
        public static Sprite Vignette => Shape("ui-vignette", 128, (p, px) => Mathf.SmoothStep(0f, 1f, (p.magnitude - 0.45f) / 0.95f));

        private static readonly Vector2 Light = new Vector2(-0.45f, 0.89f); // falls from the upper left

        /// <summary>A flat face with a cut edge: each side of the edge is lit by its direction.</summary>
        private static Color Facet(float edge, Vector2 side, float width) =>
            Gray(edge > -width ? 0.72f + 0.28f * Vector2.Dot(side, Light) : 0.84f, edge < 0f ? 1f : 0f);

        private static Color Gray(float value, float alpha) => new Color(value, value, value, alpha);

        /// <summary>A white shape of whole pixels: a pixel is drawn where the formula gives more than 0.</summary>
        private static Sprite PixelShape(string key, int size, Func<Vector2, float, float> inside, float pixelsPerUnit = 100f) =>
            SpriteFactory.Make(key, size, pixelsPerUnit, (p, px) => new Color(1f, 1f, 1f, inside(p, px) > 0f ? 1f : 0f), pixelArt: true);

        private static float OctagonEdge(Vector2 p, out Vector2 side)
        {
            float angle = Mathf.Round(Mathf.Atan2(p.y, p.x) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            side = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return Vector2.Dot(p, side) - 0.97f;
        }

        /// <summary>0 along most of the edge, up to 1 where a piece is broken off.</summary>
        private static float Chip(Vector2 p)
        {
            float around = (Mathf.Atan2(p.y, p.x) / (2f * Mathf.PI) + 0.5f) * 22f;
            int index = Mathf.FloorToInt(around);
            float size = Hash(index, 7);
            return size < 0.6f ? 0f : size * (1f - Mathf.Abs((around - index) * 2f - 1f));
        }

        /// <summary>Splits the plane into flat pieces with straight borders; each has its own random value 0..1.</summary>
        private static float Planes(Vector2 p)
        {
            int cellX = Mathf.FloorToInt(p.x), cellY = Mathf.FloorToInt(p.y);
            float nearest = float.MaxValue, value = 0f;
            for (int x = cellX - 1; x <= cellX + 1; x++)
            {
                for (int y = cellY - 1; y <= cellY + 1; y++)
                {
                    float distance = (new Vector2(x + Hash(x, y), y + Hash(y + 31, x)) - p).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    value = Hash(x + 57, y + 13);
                }
            }
            return value;
        }

        private static float Hash(int x, int y) => Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.547f, 1f);

        /// <summary>Rune-like signs made of straight strokes; coordinates −1..1, each stroke is x1, y1, x2, y2.</summary>
        private static readonly Dictionary<string, Vector4[]> glyphs = new Dictionary<string, Vector4[]>
        {
            ["agility"] = new[] { S(-.6f, -.05f, 0, .6f), S(0, .6f, .6f, -.05f), S(-.6f, -.65f, 0, 0), S(0, 0, .6f, -.65f) },
            ["survival"] = new[] { S(-.6f, .6f, .6f, .6f), S(-.6f, .6f, -.6f, -.1f), S(.6f, .6f, .6f, -.1f), S(-.6f, -.1f, 0, -.75f), S(.6f, -.1f, 0, -.75f) },
            ["magic"] = new[] { S(0, .75f, 0, -.75f), S(-.65f, .38f, .65f, -.38f), S(-.65f, -.38f, .65f, .38f) },
            ["efficiency"] = new[] { S(0, .75f, .6f, 0), S(.6f, 0, 0, -.75f), S(0, -.75f, -.6f, 0), S(-.6f, 0, 0, .75f), S(0, .22f, 0, -.22f) },
            ["upper"] = new[] { S(0, .75f, 0, -.75f), S(0, .75f, .5f, .2f), S(0, .75f, -.5f, .2f) },
            ["lower"] = new[] { S(0, .75f, 0, -.75f), S(0, -.75f, .5f, -.2f), S(0, -.75f, -.5f, -.2f) },
            ["general"] = new[] { S(0, .75f, 0, -.75f), S(0, .5f, .5f, 0), S(.5f, 0, 0, -.5f), S(0, .5f, -.5f, 0), S(-.5f, 0, 0, -.5f) },
            ["left"] = new[] { S(.3f, .6f, -.35f, 0), S(-.35f, 0, .3f, -.6f) },
            ["right"] = new[] { S(-.3f, .6f, .35f, 0), S(.35f, 0, -.3f, -.6f) },
            ["close"] = new[] { S(-.5f, .5f, .5f, -.5f), S(-.5f, -.5f, .5f, .5f) },
            ["info"] = new[] { S(0, -.6f, 0, .2f), S(0, .58f, 0, .6f) },
            ["play"] = new[] { S(-.4f, .6f, .55f, 0), S(.55f, 0, -.4f, -.6f), S(-.4f, -.6f, -.4f, .6f) },
            ["heroes"] = new[] { S(0, .75f, 0, -.75f), S(-.55f, .75f, 0, 0), S(.55f, .75f, 0, 0) },
            ["beasts"] = new[] { S(-.6f, .7f, -.35f, .1f), S(.6f, .7f, .35f, .1f), S(-.35f, .1f, .35f, .1f), S(-.35f, .1f, 0, -.7f), S(.35f, .1f, 0, -.7f) },
            ["shard"] = new[] { S(-.1f, .75f, .45f, .25f), S(.45f, .25f, .1f, -.75f), S(.1f, -.75f, -.45f, -.1f), S(-.45f, -.1f, -.1f, .75f), S(-.45f, -.1f, .45f, .25f) },
            ["lock"] = new[] { S(-.5f, .1f, .5f, .1f), S(.5f, .1f, .5f, -.65f), S(.5f, -.65f, -.5f, -.65f), S(-.5f, -.65f, -.5f, .1f), S(-.3f, .1f, -.3f, .6f), S(-.3f, .6f, .3f, .6f), S(.3f, .6f, .3f, .1f) },
            ["runes"] = new[] { S(0, .8f, .6f, .4f), S(.6f, .4f, .6f, -.4f), S(.6f, -.4f, 0, -.8f), S(0, -.8f, -.6f, -.4f), S(-.6f, -.4f, -.6f, .4f), S(-.6f, .4f, 0, .8f), S(0, .4f, 0, -.4f), S(0, .4f, .25f, .15f) },
            ["charm-damage"] = new[] { S(-.6f, -.65f, .6f, .65f), S(.6f, .65f, .6f, .2f), S(.6f, .65f, .15f, .65f), S(-.55f, -.1f, -.05f, -.6f) },
            ["charm-radius"] = new[] { S(-.7f, 0, 0, .7f), S(0, .7f, .7f, 0), S(.7f, 0, 0, -.7f), S(0, -.7f, -.7f, 0), S(-.2f, 0, .2f, 0), S(0, .2f, 0, -.2f) },
            ["charm-range"] = new[] { S(-.75f, 0, .75f, 0), S(.75f, 0, .35f, .4f), S(.75f, 0, .35f, -.4f), S(-.75f, .35f, -.75f, -.35f) },
            ["charm-cooldown"] = new[] { S(-.5f, .7f, .5f, .7f), S(-.5f, -.7f, .5f, -.7f), S(-.45f, .7f, .45f, -.7f), S(.45f, .7f, -.45f, -.7f) },
            ["charm-charmxp"] = new[] { S(0, .75f, .2f, .2f), S(.2f, .2f, .75f, 0), S(.75f, 0, .2f, -.2f), S(.2f, -.2f, 0, -.75f), S(0, -.75f, -.2f, -.2f), S(-.2f, -.2f, -.75f, 0), S(-.75f, 0, -.2f, .2f), S(-.2f, .2f, 0, .75f) },
            ["charm-projectiles"] = new[] { S(-.75f, .35f, .35f, .35f), S(.35f, .35f, 0, .7f), S(.35f, .35f, 0, 0), S(-.75f, -.45f, -.05f, -.45f), S(.5f, -.1f, .5f, -.8f), S(.15f, -.45f, .85f, -.45f) },
            ["charm-lifesteal"] = new[] { S(0, .75f, -.5f, -.1f), S(0, .75f, .5f, -.1f), S(-.5f, -.1f, 0, -.7f), S(.5f, -.1f, 0, -.7f), S(-.22f, -.15f, .22f, -.15f), S(0, .07f, 0, -.37f) },
            ["rune0"] = new[] { S(-.2f, .75f, -.2f, -.75f), S(-.2f, .3f, .45f, .75f), S(-.2f, -.15f, .45f, .3f) },
            ["rune1"] = new[] { S(-.35f, .75f, -.35f, -.75f), S(.35f, .75f, .35f, -.75f), S(-.35f, .25f, .35f, -.25f) },
            ["rune2"] = new[] { S(-.3f, .75f, -.3f, -.75f), S(-.3f, .4f, .4f, 0), S(.4f, 0, -.3f, -.4f) },
            ["rune3"] = new[] { S(.4f, .75f, -.35f, .2f), S(-.35f, .2f, .35f, -.2f), S(.35f, -.2f, -.4f, -.75f) },
            ["rune4"] = new[] { S(-.5f, .7f, .5f, -.7f), S(.5f, .7f, -.5f, -.7f) },
            ["rune5"] = new[] { S(-.4f, .75f, -.4f, -.75f), S(-.4f, .75f, .4f, .3f), S(.4f, .3f, .4f, -.75f) },
        };

        private static Vector4 S(float x1, float y1, float x2, float y2) => new Vector4(x1, y1, x2, y2);

        public static Sprite Glyph(string id) => Strokes("glyph-" + id, glyphs[id]);

        /// <summary>The symbol of a rune, drawn from the lines stored in its RuneData.</summary>
        public static Sprite Glyph(RuneData rune) => rune.symbol == null || rune.symbol.Length == 0
            ? Glyph("rune0")
            : Strokes("symbol-" + string.Join("|", rune.symbol), rune.symbol); // the lines are the key: an edited symbol is redrawn

        /// <summary>The own sign of a character, or the sign of the class if there is none.</summary>
        public static Sprite Glyph(CharacterData character) => character.symbol == null || character.symbol.Length == 0
            ? Glyph(GlyphOf(character.characterClass))
            : Strokes("symbol-" + string.Join("|", character.symbol), character.symbol);

        public static Sprite Glyph(TalentData talent) => talent.symbol == null || talent.symbol.Length == 0
            ? Glyph("rune0")
            : Strokes("symbol-" + string.Join("|", talent.symbol), talent.symbol);

        public static Sprite Glyph(CharmType type) => Glyph("charm-" + type.ToString().ToLowerInvariant());

        private const int GlyphPixels = 40;

        private static Sprite Strokes(string key, Vector4[] strokes) => PixelShape("px-" + key, GlyphPixels, (p, px) =>
        {
            // Every stroke is a rectangle, so the ends and corners are square, as if cut in stone
            float halfWidth = Mathf.Max(0.095f, px * 0.55f);
            float nearest = float.MaxValue;
            foreach (Vector4 s in strokes)
            {
                Vector2 a = new Vector2(s.x, s.y), b = new Vector2(s.z, s.w), along = (b - a).normalized, q = p - (a + b) * 0.5f;
                float length = Mathf.Abs(Vector2.Dot(q, along)) - (b - a).magnitude * 0.5f;
                float side = Mathf.Abs(q.x * along.y - q.y * along.x);
                nearest = Mathf.Min(nearest, Mathf.Max(length, side) - halfWidth);
            }
            return -nearest;
        }, GlyphPixels / 1.28f); // 1.28 units wide in the world (altar, pickups, characters)

        public static string GlyphOf(ArtifactType type) => type.ToString().ToLowerInvariant();
        public static string GlyphOf(CharacterClass cls) => cls.ToString().ToLowerInvariant();

        /// <summary>A white sprite that only has a shape: the formula gives the opacity of every point.</summary>
        private static Sprite Shape(string key, int size, Func<Vector2, float, float> alpha, float border = 0f) =>
            SpriteFactory.Make(key, size, 100f, (p, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(p, px))), border);

        // ---------- Elements ----------

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Left = new Vector2(0f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);

        /// <summary>Anchors the element to a point of its parent, with the pivot at the same point.</summary>
        public static T Place<T>(T element, Vector2 anchor, float x, float y, float width, float height) where T : Component
        {
            var rect = (RectTransform)element.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return element;
        }

        public static T Stretch<T>(T element, float inset = 0f) where T : Component
        {
            var rect = (RectTransform)element.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return element;
        }

        public static RectTransform Group(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var image = Group(name, parent).gameObject.AddComponent<PixelImage>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        /// <summary>A panel in a carved frame.</summary>
        public static Image PanelBox(string name, Transform parent, Color color, Color outline, bool raycast = false)
        {
            Image panel = Image(name, parent, Box, color, raycast);
            Stretch(Image("Outline", panel.transform, BoxOutline, outline));
            return panel;
        }

        public static Text Label(string name, Transform parent, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
        {
            Text text = Group(name, parent).gameObject.AddComponent<PixelText>();
            text.font = !bold ? Font : size >= TitleSize ? TitleFont : BoldFont;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        /// <summary>A button; a glyph stands at the left edge, or in the center if there is no label.</summary>
        public static Button Button(string name, Transform parent, string label, int size, Color color, UnityAction onClick,
            string glyph = null)
        {
            Image back = PanelBox(name, parent, color, Outline, raycast: true);
            var button = back.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            back.gameObject.AddComponent<UiHoverScale>();

            bool hasLabel = !string.IsNullOrEmpty(label);
            if (hasLabel) Stretch(Label("Text", back.transform, label, size, TextMain));
            if (glyph != null)
            {
                Image icon = Image("Glyph", back.transform, Glyph(glyph), hasLabel ? Accent : TextMain);
                Place(icon, hasLabel ? Left : Center, hasLabel ? 26f : 0f, 0f, size * 1.1f, size * 1.1f);
            }
            return button;
        }

        /// <summary>Fills the row with tabs around its center; the chosen one is highlighted. Call it again after a switch.</summary>
        public static void Tabs(RectTransform row, int selected, float width, params (string name, string label, string glyph, UnityAction onClick)[] tabs)
        {
            const float gap = 20f;
            Clear(row);
            for (int i = 0; i < tabs.Length; i++)
            {
                Button tab = Button(tabs[i].name, row, tabs[i].label, 28, i == selected ? Primary : PanelLight, tabs[i].onClick, tabs[i].glyph);
                Place(tab, Center, (i - (tabs.Length - 1) / 2f) * (width + gap), 0f, width, row.sizeDelta.y);
            }
        }

        /// <summary>A button with the portrait and the name of a character; a locked one has a lock instead of the portrait.</summary>
        public static Button HeroTile(Transform parent, CharacterData character, bool open, float width, float height, UnityAction onClick, out Image portrait)
        {
            Button tile = Button("Tile " + character.name, parent, null, 20, PanelLight, onClick);
            portrait = Place(Image("Portrait", tile.transform, Octagon, Color.white), Top, 0f, -18f, height - 80f, height - 80f);
            Image glyph = Place(Image("Glyph", portrait.transform, null, GlyphDark), Center, 0f, 0f, 50f, 50f);
            Portrait(portrait, glyph, open ? character : null);
            Place(Label("Name", tile.transform, character.Title, 22, open ? TextMain : TextMuted, bold: true), Bottom, 0f, 18f, width - 12f, 34f);
            return tile;
        }

        /// <summary>Gives the look of the menus to a button placed in the scene by hand.</summary>
        public static void Restyle(Button button, Color color, string label)
        {
            Image back = button.GetComponent<Image>();
            back.sprite = Box;
            back.type = UnityEngine.UI.Image.Type.Sliced;
            back.color = color;
            Stretch(Image("Outline", back.transform, BoxOutline, Outline));
            button.gameObject.AddComponent<UiHoverScale>();
            foreach (Text text in button.GetComponentsInChildren<Text>(true))
            {
                text.font = Font;
                text.text = label;
                text.color = TextMain;
                text.transform.SetAsLastSibling();
            }
        }

        /// <summary>Shows a character in a portrait frame: the drawn picture if there is one, otherwise the sign on the character's color.</summary>
        /// <param name="face">The octagon behind the glyph.</param>
        /// <param name="character">null = an empty place.</param>
        public static void Portrait(Image face, Image glyph, CharacterData character)
        {
            Sprite picture = character == null ? null : character.portrait != null ? character.portrait : character.sprite;
            face.sprite = picture != null ? picture : Octagon;
            face.preserveAspect = true;
            face.color = picture != null ? Color.white : character != null ? Soft(character.color) : TextMuted;
            glyph.enabled = picture == null;
            glyph.sprite = character != null ? Glyph(character) : Glyph("lock");
        }

        /// <summary>Size of the glyph in a medallion, part of the medallion.</summary>
        public const float MedallionGlyph = 0.56f;

        /// <summary>A badge: a dark cut gem with a colored rim and glyph. The color is softened here, pass the bright one.</summary>
        public static RectTransform Medallion(string name, Transform parent, Sprite glyph, Color color, float size)
        {
            color = Soft(color);
            RectTransform badge = Group(name, parent);
            Stretch(Image("Glow", badge, Glow, VfxSprites.WithAlpha(color, 0.22f)), -size * 0.35f);
            Stretch(Image("Back", badge, Octagon, Color.Lerp(color, Background, 0.72f)));
            Stretch(Image("Rim", badge, BadgeRim, VfxSprites.WithAlpha(color, 0.8f)));
            Place(Image("Glyph", badge, glyph, Color.Lerp(color, Color.white, 0.25f)), Center, 0f, 0f, size * MedallionGlyph, size * MedallionGlyph);
            return badge;
        }

        /// <summary>A vertical scroll area filling the parent; returns the content (its width follows the area).</summary>
        public static RectTransform Scroll(Transform parent, float inset)
        {
            // The transparent image catches the mouse wheel everywhere, not only over the texts
            Image area = Stretch(Image("Scroll", parent, null, Color.clear, raycast: true), inset);
            area.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Group("Content", area.transform);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = (RectTransform)area.transform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45f;
            return content;
        }

        /// <summary>Removes all children (at once from the screen, Destroy itself works at the end of the frame).</summary>
        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
