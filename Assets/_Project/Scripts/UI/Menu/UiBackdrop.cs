using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Animated menu background: dark color, two soft glows, a slowly turning rune circle and runes drifting up.
    /// Purely decorative. Create it first, so everything else is drawn above it.
    /// </summary>
    public class UiBackdrop : MonoBehaviour
    {
        private const int DriftingRunes = 16;
        private const int CircleRunes = 12;
        private const int RuneKinds = 6; // glyphs "rune0".."rune5" in UiKit

        private class Drifter
        {
            public RectTransform rect;
            public Image image;
            public float speed, sway, phase, alpha;
        }

        private readonly List<Drifter> drifters = new List<Drifter>();
        private RectTransform circle;

        public static UiBackdrop Create(Transform parent, float circleSize, float circleAlpha)
        {
            Image back = UiKit.Stretch(UiKit.Image("Backdrop", parent, null, UiKit.Background));
            var backdrop = back.gameObject.AddComponent<UiBackdrop>();
            backdrop.Build(circleSize, circleAlpha);
            return backdrop;
        }

        private void Build(float size, float alpha)
        {
            UiKit.Place(UiKit.Image("Glow Violet", transform, UiKit.Glow, new Color(0.45f, 0.3f, 0.9f, 0.3f)), UiKit.Center, -500f, 250f, 1900f, 1500f);
            UiKit.Place(UiKit.Image("Glow Gold", transform, UiKit.Glow, new Color(0.9f, 0.6f, 0.25f, 0.16f)), UiKit.Center, 600f, -350f, 1700f, 1300f);

            Color line = UiKit.Accent;
            line.a = alpha;
            circle = UiKit.Place(UiKit.Group("Rune Circle", transform), UiKit.Center, 0f, 0f, size, size);
            UiKit.Stretch(UiKit.Image("Outer", circle, UiKit.RingThin, line));
            UiKit.Stretch(UiKit.Image("Inner", circle, UiKit.RingThin, line), size * 0.07f);
            for (int i = 0; i < CircleRunes; i++)
            {
                float angle = i * 360f / CircleRunes;
                Image rune = UiKit.Image("Rune", circle, UiKit.Glyph("rune" + i % RuneKinds), line);
                Vector2 at = Quaternion.Euler(0f, 0f, angle) * Vector2.up * (size * 0.451f);
                UiKit.Place(rune, UiKit.Center, at.x, at.y, size * 0.042f, size * 0.042f);
                rune.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            for (int i = 0; i < DriftingRunes; i++)
            {
                float runeSize = Random.Range(28f, 64f);
                Image image = UiKit.Image("Drifting Rune", transform, UiKit.Glyph("rune" + i % RuneKinds), UiKit.Accent);
                UiKit.Place(image, UiKit.Center, Random.Range(-940f, 940f), Random.Range(-560f, 560f), runeSize, runeSize);
                drifters.Add(new Drifter
                {
                    image = image,
                    rect = image.rectTransform,
                    speed = Random.Range(8f, 24f),
                    sway = Random.Range(10f, 40f),
                    phase = Random.value * 10f,
                    alpha = Random.Range(0.04f, 0.13f),
                });
            }
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            circle.Rotate(0f, 0f, -3f * delta);

            foreach (Drifter drifter in drifters)
            {
                Vector2 position = drifter.rect.anchoredPosition;
                position.y += drifter.speed * delta;
                position.x += Mathf.Sin(Time.unscaledTime * 0.4f + drifter.phase) * drifter.sway * delta;
                if (position.y > 600f) position = new Vector2(Random.Range(-940f, 940f), -600f);
                drifter.rect.anchoredPosition = position;

                Color color = UiKit.Accent;
                color.a = drifter.alpha * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime + drifter.phase));
                drifter.image.color = color;
            }
        }
    }
}
