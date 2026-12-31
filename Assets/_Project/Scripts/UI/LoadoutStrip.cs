using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// A row of the taken runes (with their level) at the bottom center of the HUD, smaller charms (with their count) above it.
    /// A badge flashes when it is added or upgraded. Created by PauseMenu, which already knows both systems.
    /// </summary>
    public class LoadoutStrip : MonoBehaviour
    {
        private const float RuneSize = 56f, CharmSize = 38f, Gap = 14f, Grow = 0.45f;

        private class Badge
        {
            public RectTransform rect;
            public Text count;
            public int value;
            public float flash;
        }

        private readonly Dictionary<Object, Badge> badges = new Dictionary<Object, Badge>();
        private RectTransform runeRow, charmRow;
        private CanvasGroup group;
        private RuneSystem runes;
        private CharmSystem charms;

        public static LoadoutStrip Create(Transform canvas, RuneSystem runes, CharmSystem charms)
        {
            RectTransform root = UiKit.Stretch(UiKit.Group("Loadout", HudRoot.Get(canvas)));
            RectTransform runeRow = UiKit.Place(UiKit.Group("Runes", root), UiKit.Bottom, 0f, 26f, 0f, RuneSize);
            var strip = root.gameObject.AddComponent<LoadoutStrip>();
            strip.group = root.gameObject.AddComponent<CanvasGroup>();
            strip.runes = runes;
            strip.charms = charms;
            strip.runeRow = runeRow;
            strip.charmRow = UiKit.Place(UiKit.Group("Charms", root), UiKit.Bottom, 0f, RuneSize + 40f, 0f, CharmSize);
            if (runes != null)
            {
                runes.RuneChanged += strip.OnRuneChanged;
                runes.RuneRemoved += strip.OnRuneRemoved;
            }
            if (charms != null) charms.Changed += strip.OnCharmsChanged;
            return strip;
        }

        private void OnDestroy()
        {
            if (runes != null)
            {
                runes.RuneChanged -= OnRuneChanged;
                runes.RuneRemoved -= OnRuneRemoved;
            }
            if (charms != null) charms.Changed -= OnCharmsChanged;
        }

        private void OnRuneChanged(RuneBehaviour rune) =>
            Show(rune.Data, rune.Level, runeRow, RuneSize, UiKit.Glyph(rune.Data), rune.Data.color,
                rune.Data is UltraRuneData ? "" : rune.Level.ToString()); // an ultra rune has no levels

        private void OnRuneRemoved(RuneData rune)
        {
            if (!badges.TryGetValue(rune, out Badge badge)) return;
            badges.Remove(rune);
            badge.rect.SetParent(null, false); // Destroy itself works at the end of the frame
            Destroy(badge.rect.gameObject);
            Arrange(runeRow, RuneSize);
        }

        private void OnCharmsChanged()
        {
            foreach (KeyValuePair<CharmData, int> taken in charms.Taken)
                Show(taken.Key, taken.Value, charmRow, CharmSize, UiKit.Glyph(taken.Key.type), UiKit.Of(taken.Key.type), "×" + taken.Value);
        }

        private void Show(Object key, int value, RectTransform row, float size, Sprite glyph, Color color, string label)
        {
            if (!badges.TryGetValue(key, out Badge badge))
            {
                badge = new Badge { rect = UiKit.Medallion(key.name, row, glyph, color, size) };
                Arrange(row, size);
                badge.count = UiKit.Label("Count", badge.rect, "", 17, UiKit.TextMain, TextAnchor.LowerRight, bold: true);
                UiKit.Stretch(badge.count, -5f);
                badge.count.gameObject.AddComponent<Outline>().effectColor = Color.black;
                badges.Add(key, badge);
            }
            if (badge.value == value) return;
            badge.value = value;
            badge.count.text = label;
            badge.flash = 1f;
        }

        /// <summary>The badges stand in one row around its center.</summary>
        private static void Arrange(RectTransform row, float size)
        {
            for (int i = 0; i < row.childCount; i++)
                UiKit.Place((RectTransform)row.GetChild(i), UiKit.Center, (i - (row.childCount - 1) / 2f) * (size + Gap), 0f, size, size);
        }

        private void Update()
        {
            // Other screens stop the time: the row would show through under their texts
            group.alpha = Time.timeScale > 0f ? 1f : 0f;

            foreach (Badge badge in badges.Values)
            {
                if (badge.flash <= 0f) continue;
                badge.flash = Mathf.Max(0f, badge.flash - Time.unscaledDeltaTime * 2.5f);
                badge.rect.localScale = Vector3.one * (1f + Grow * badge.flash * badge.flash);
            }
        }
    }
}
