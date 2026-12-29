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
        public static readonly Color Background = new Color(0.055f, 0.055f, 0.1f);
        public static readonly Color Panel = new Color(0.115f, 0.115f, 0.19f, 0.97f);
        public static readonly Color PanelLight = new Color(0.175f, 0.175f, 0.28f);
        public static readonly Color Primary = new Color(0.36f, 0.27f, 0.62f);
        public static readonly Color Outline = new Color(0.36f, 0.35f, 0.52f, 0.7f);
        public static readonly Color Accent = new Color(0.95f, 0.76f, 0.38f);
        public static readonly Color TextMain = new Color(0.94f, 0.92f, 0.87f);
        public static readonly Color TextMuted = new Color(0.64f, 0.63f, 0.74f);
        public static readonly Color Good = new Color(0.5f, 0.92f, 0.62f);
        public static readonly Color GlyphDark = new Color(0f, 0f, 0f, 0.55f);

        private static Font font, boldFont;

        /// <summary>The font of the whole game: Assets/_Project/Resources/Fonts. To change it, put another file there and its name here.</summary>
        public static Font Font => font != null ? font : font = Resources.Load<Font>("Fonts/MPLUSRounded1c-Medium");

        /// <summary>A separate bold file: FontStyle.Bold and the b tag only smear the regular letters, so they are not used.</summary>
        public static Font BoldFont => boldFont != null ? boldFont : boldFont = Resources.Load<Font>("Fonts/MPLUSRounded1c-Bold");

        public static Color Of(ArtifactType type)
        {
            switch (type)
            {
                case ArtifactType.Agility: return new Color(0.36f, 0.78f, 0.5f);
                case ArtifactType.Survival: return new Color(0.88f, 0.38f, 0.4f);
                case ArtifactType.Magic: return new Color(0.62f, 0.45f, 0.95f);
                case ArtifactType.Efficiency: return new Color(0.92f, 0.68f, 0.28f);
                default: return TextMuted;
            }
        }

        public static Color Of(FloorTier tier)
        {
            switch (tier)
            {
                case FloorTier.Low: return new Color(0.45f, 0.5f, 1f);
                case FloorTier.High: return new Color(1f, 0.7f, 0.35f);
                default: return new Color(0.42f, 0.85f, 0.55f);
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
                default: return new Color(0.42f, 0.95f, 0.62f);
            }
        }

        public static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        // ---------- Shapes ----------

        /// <summary>A panel with square corners (sliced, so the border keeps its thickness at any size).</summary>
        public static Sprite Box => Shape("box", 64, (p, px) => Cover(BoxEdge(p), px), 24f);
        public static Sprite BoxOutline => Shape("box-outline", 64, (p, px) => Cover(Mathf.Abs(BoxEdge(p) + 0.05f) - 0.035f, px), 24f);
        public static Sprite Octagon => Shape("octagon", 256, (p, px) => Cover(OctagonRadius(p) - 0.97f, px));
        public static Sprite OctagonOutline => Shape("octagon-outline", 256, (p, px) => Cover(Mathf.Abs(OctagonRadius(p) - 0.95f) - 0.012f, px));
        public static Sprite RingThin => Shape("ring-thin", 512, (p, px) => Cover(Mathf.Abs(p.magnitude - 0.97f) - 0.006f, px));
        public static Sprite Glow => Shape("glow", 128, (p, px) => Mathf.Pow(Mathf.Clamp01(1f - p.magnitude), 2f));

        private static float BoxEdge(Vector2 p) => Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.98f;

        /// <summary>Like the distance from the center, but equal along the sides of an octagon instead of a circle.</summary>
        public static float OctagonRadius(Vector2 p)
        {
            float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y);
            return Mathf.Max(Mathf.Max(x, y), (x + y) * 0.70711f);
        }

        /// <summary>
        /// The top right quarter of an octagonal ring with straight, even gaps to its neighbours.
        /// Turn it by 90° to get the other quarters.
        /// </summary>
        public static Sprite RingQuarter => Shape("ring-quarter", 512, (p, px) =>
        {
            const float inner = 0.36f, outer = 0.985f, halfGap = 0.014f;
            float ring = Mathf.Abs(OctagonRadius(p) - (inner + outer) / 2f) - (outer - inner) / 2f;
            return Cover(Mathf.Max(ring, halfGap - Mathf.Min(p.x, p.y)), px);
        });

        private static float Cover(float distance, float pixel) => SpriteFactory.Cover(distance, pixel);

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
            ["lock"] = new[] { S(-.5f, .1f, .5f, .1f), S(.5f, .1f, .5f, -.65f), S(.5f, -.65f, -.5f, -.65f), S(-.5f, -.65f, -.5f, .1f), S(-.3f, .1f, -.3f, .6f), S(-.3f, .6f, .3f, .6f), S(.3f, .6f, .3f, .1f) },
            ["runes"] = new[] { S(0, .8f, .6f, .4f), S(.6f, .4f, .6f, -.4f), S(.6f, -.4f, 0, -.8f), S(0, -.8f, -.6f, -.4f), S(-.6f, -.4f, -.6f, .4f), S(-.6f, .4f, 0, .8f), S(0, .4f, 0, -.4f), S(0, .4f, .25f, .15f) },
            ["charm-damage"] = new[] { S(-.6f, -.65f, .6f, .65f), S(.6f, .65f, .6f, .2f), S(.6f, .65f, .15f, .65f), S(-.55f, -.1f, -.05f, -.6f) },
            ["charm-radius"] = new[] { S(-.7f, 0, 0, .7f), S(0, .7f, .7f, 0), S(.7f, 0, 0, -.7f), S(0, -.7f, -.7f, 0), S(-.2f, 0, .2f, 0), S(0, .2f, 0, -.2f) },
            ["charm-range"] = new[] { S(-.75f, 0, .75f, 0), S(.75f, 0, .35f, .4f), S(.75f, 0, .35f, -.4f), S(-.75f, .35f, -.75f, -.35f) },
            ["charm-cooldown"] = new[] { S(-.5f, .7f, .5f, .7f), S(-.5f, -.7f, .5f, -.7f), S(-.45f, .7f, .45f, -.7f), S(.45f, .7f, -.45f, -.7f) },
            ["charm-charmxp"] = new[] { S(0, .75f, .2f, .2f), S(.2f, .2f, .75f, 0), S(.75f, 0, .2f, -.2f), S(.2f, -.2f, 0, -.75f), S(0, -.75f, -.2f, -.2f), S(-.2f, -.2f, -.75f, 0), S(-.75f, 0, -.2f, .2f), S(-.2f, .2f, 0, .75f) },
            ["charm-projectiles"] = new[] { S(-.75f, .35f, .35f, .35f), S(.35f, .35f, 0, .7f), S(.35f, .35f, 0, 0), S(-.75f, -.45f, -.05f, -.45f), S(.5f, -.1f, .5f, -.8f), S(.15f, -.45f, .85f, -.45f) },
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

        public static Sprite Glyph(CharmType type) => Glyph("charm-" + type.ToString().ToLowerInvariant());

        private static Sprite Strokes(string key, Vector4[] strokes) => Shape(key, 128, (p, px) =>
        {
            // Every stroke is a rectangle, so the ends and corners are square, as if cut in stone
            const float halfWidth = 0.085f;
            float nearest = float.MaxValue;
            foreach (Vector4 s in strokes)
            {
                Vector2 a = new Vector2(s.x, s.y), b = new Vector2(s.z, s.w), along = (b - a).normalized, q = p - (a + b) * 0.5f;
                float length = Mathf.Abs(Vector2.Dot(q, along)) - (b - a).magnitude * 0.5f;
                float side = Mathf.Abs(q.x * along.y - q.y * along.x);
                nearest = Mathf.Min(nearest, Mathf.Max(length, side) - halfWidth);
            }
            return Cover(nearest, px);
        });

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
            var image = Group(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        /// <summary>A panel with a thin border.</summary>
        public static Image PanelBox(string name, Transform parent, Color color, Color outline, bool raycast = false)
        {
            Image panel = Image(name, parent, Box, color, raycast);
            Stretch(Image("Outline", panel.transform, BoxOutline, outline));
            return panel;
        }

        public static Text Label(string name, Transform parent, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
        {
            var text = Group(name, parent).gameObject.AddComponent<Text>();
            text.font = bold ? BoldFont : Font;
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
            Image back = PanelBox(name, parent, color, Color.Lerp(color, Color.white, 0.25f), raycast: true);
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

        /// <summary>A badge: a soft glow, a dark octagon with a colored rim and a colored glyph.</summary>
        public static RectTransform Medallion(string name, Transform parent, Sprite glyph, Color color, float size)
        {
            RectTransform badge = Group(name, parent);
            Stretch(Image("Glow", badge, Glow, new Color(color.r, color.g, color.b, 0.4f)), -size * 0.4f);
            Stretch(Image("Back", badge, Octagon, Color.Lerp(color, Background, 0.78f)));
            Stretch(Image("Rim", badge, OctagonOutline, color));
            Place(Image("Glyph", badge, glyph, Color.Lerp(color, Color.white, 0.3f)), Center, 0f, 0f, size * 0.56f, size * 0.56f);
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
