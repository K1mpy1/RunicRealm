using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Badges of the taken runes (with their level) and charms (with their count) in the bottom left corner of the HUD.
    /// A badge flashes when it is added or upgraded. Created by PauseMenu, which already knows both systems.
    /// </summary>
    public class LoadoutStrip : MonoBehaviour
    {
        private const float RuneSize = 54f, CharmSize = 42f, Gap = 14f, Grow = 0.45f;

        private class Badge
        {
            public RectTransform rect;
            public Text count;
            public int value;
            public float flash;
        }

        private readonly Dictionary<Object, Badge> badges = new Dictionary<Object, Badge>();
        private RectTransform runeRow, charmRow;
        private RuneSystem runes;
        private CharmSystem charms;

        public static LoadoutStrip Create(Transform canvas, RuneSystem runes, CharmSystem charms)
        {
            RectTransform root = UiKit.Group("Loadout Strip", canvas);
            root.SetAsFirstSibling(); // under all panels
            UiKit.Place(root, Vector2.zero, 28f, 48f, 900f, 130f);
            var strip = root.gameObject.AddComponent<LoadoutStrip>();
            strip.runes = runes;
            strip.charms = charms;
            strip.runeRow = UiKit.Place(UiKit.Group("Runes", root), Vector2.zero, 0f, 0f, 900f, RuneSize);
            strip.charmRow = UiKit.Place(UiKit.Group("Charms", root), Vector2.zero, 0f, RuneSize + Gap, 900f, CharmSize);
            if (runes != null) runes.RuneChanged += strip.OnRuneChanged;
            if (charms != null) charms.Changed += strip.OnCharmsChanged;
            return strip;
        }

        private void OnDestroy()
        {
            if (runes != null) runes.RuneChanged -= OnRuneChanged;
            if (charms != null) charms.Changed -= OnCharmsChanged;
        }

        private void OnRuneChanged(RuneBehaviour rune) =>
            Show(rune.Data, rune.Level, runeRow, RuneSize, UiKit.Glyph(rune.Data), rune.Data.color, rune.Level.ToString());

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
                int index = row.childCount - 1;
                UiKit.Place(badge.rect, UiKit.Left, index * (size + Gap), 0f, size, size);
                badge.count = UiKit.Label("Count", badge.rect, "", 20, Color.white, TextAnchor.LowerRight, bold: true);
                UiKit.Stretch(badge.count, -5f);
                badge.count.gameObject.AddComponent<Outline>().effectColor = Color.black;
                badges.Add(key, badge);
            }
            if (badge.value == value) return;
            badge.value = value;
            badge.count.text = label;
            badge.flash = 1f;
        }

        private void Update()
        {
            foreach (Badge badge in badges.Values)
            {
                if (badge.flash <= 0f) continue;
                badge.flash = Mathf.Max(0f, badge.flash - Time.unscaledDeltaTime * 2.5f);
                badge.rect.localScale = Vector3.one * (1f + Grow * badge.flash * badge.flash);
            }
        }
    }
}
