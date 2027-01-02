using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Animated menu background: a violet night with twinkling pixel stars, a big slowly turning magic circle
    /// with runes, and a few runes drifting up. Purely decorative. Create it first, so everything else is drawn above it.
    /// </summary>
    public class UiBackdrop : MonoBehaviour
    {
        private const int Stars = 70;
        private const int DriftingRunes = 7;
        private const int CircleRunes = 12;
        private const int RuneKinds = 6; // glyphs "rune0".."rune5" in UiKit

        private class Twinkle
        {
            public RectTransform rect;
            public Image image;
            public Color color;
            public float speed, phase, alpha, rise, height;
        }

        private readonly List<Twinkle> twinkles = new List<Twinkle>();
        private RectTransform circle;
        private Canvas canvas;

        public static UiBackdrop Create(Transform parent, float circleSize, float circleAlpha)
        {
            Image back = UiKit.Stretch(UiKit.Image("Backdrop", parent, null, UiKit.Background));
            var backdrop = back.gameObject.AddComponent<UiBackdrop>();
            backdrop.Build(circleSize, circleAlpha);
            return backdrop;
        }

        private void Build(float size, float alpha)
        {
            UiKit.Place(UiKit.Image("Glow Violet", transform, UiKit.Glow, new Color(0.34f, 0.16f, 0.75f, 0.5f)), UiKit.Center, 0f, 120f, 2300f, 1700f).material = VfxMaterials.UiGlow;
            UiKit.Place(UiKit.Image("Glow Blue", transform, UiKit.Glow, new Color(0.05f, 0.4f, 0.6f, 0.3f)), UiKit.Center, 0f, -620f, 2600f, 900f).material = VfxMaterials.UiGlow;

            for (int i = 0; i < Stars; i++)
            {
                float side = PixelImage.PixelUnits * (Random.value < 0.8f ? 1f : 2f);
                Color color = Random.value < 0.25f ? UiKit.Accent : Color.Lerp(Color.white, UiKit.Gem, Random.value * 0.6f);
                Add(UiKit.Image("Star", transform, null, color), side, Random.Range(0.8f, 2.5f), Random.Range(0.35f, 0.95f), 0f);
            }

            Color line = Color.Lerp(UiKit.Gem, Color.white, 0.25f);
            line.a = alpha;
            circle = UiKit.Place(UiKit.Group("Rune Circle", transform), UiKit.Center, 0f, 0f, size, size);
            UiKit.Stretch(UiKit.Image("Lines", circle, UiKit.MagicCircle, line)).material = VfxMaterials.UiShape;
            for (int i = 0; i < CircleRunes; i++)
            {
                float angle = i * 360f / CircleRunes;
                Image rune = UiKit.Image("Rune", circle, UiKit.Glyph("rune" + i % RuneKinds), line);
                Vector2 at = Quaternion.Euler(0f, 0f, angle) * Vector2.up * (size * 0.4525f);
                UiKit.Place(rune, UiKit.Center, at.x, at.y, size * 0.045f, size * 0.045f);
                rune.material = VfxMaterials.UiShape;
                rune.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            for (int i = 0; i < DriftingRunes; i++)
                Add(UiKit.Image("Drifting Rune", transform, UiKit.Glyph("rune" + i % RuneKinds), UiKit.Gem),
                    Random.Range(30f, 60f), 1f, Random.Range(0.1f, 0.25f), Random.Range(8f, 22f));

            UiKit.Stretch(UiKit.Image("Vignette", transform, UiKit.Vignette, new Color(0f, 0f, 0f, 0.55f))).material = VfxMaterials.UiGlow;
        }

        private void Add(Image image, float size, float speed, float alpha, float rise)
        {
            float height = Random.Range(-560f, 560f);
            UiKit.Place(image, UiKit.Center, OnGrid(Random.Range(-940f, 940f)), OnGrid(height), size, size);
            twinkles.Add(new Twinkle
            {
                image = image, rect = image.rectTransform, color = image.color,
                speed = speed, phase = Random.value * 10f, alpha = alpha, rise = rise, height = height,
            });
        }

        private void Update()
        {
            if (canvas == null) canvas = GetComponentInParent<Canvas>().rootCanvas;
            VfxMaterials.SetUiPixel(VisualConfig.Current.PixelBlock(canvas.pixelRect.height));

            circle.Rotate(0f, 0f, -3f * Time.unscaledDeltaTime);
            foreach (Twinkle twinkle in twinkles)
            {
                float wave = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * twinkle.speed + twinkle.phase);
                twinkle.image.color = VfxSprites.WithAlpha(twinkle.color, twinkle.alpha * wave);
                if (twinkle.rise <= 0f) continue;

                float x = twinkle.rect.anchoredPosition.x;
                twinkle.height += twinkle.rise * Time.unscaledDeltaTime;
                if (twinkle.height > 600f)
                {
                    twinkle.height = -600f;
                    x = OnGrid(Random.Range(-940f, 940f));
                }
                twinkle.rect.anchoredPosition = new Vector2(x, OnGrid(twinkle.height));
            }
        }

        // Moves by whole pixels
        private static float OnGrid(float units) => Mathf.Round(units / PixelImage.PixelUnits) * PixelImage.PixelUnits;
    }
}
