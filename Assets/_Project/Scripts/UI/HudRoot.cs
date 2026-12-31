using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// The common parent of all battle HUD parts. It is the first child of the canvas,
    /// so the choice, pause and defeat panels are always drawn above the HUD.
    /// </summary>
    public static class HudRoot
    {
        private const string RootName = "HUD";

        /// <summary>The HUD group of this canvas; created on the first call.</summary>
        public static RectTransform Get(Transform canvas)
        {
            Transform existing = canvas.Find(RootName);
            if (existing != null) return (RectTransform)existing;

            RectTransform root = UiKit.Stretch(UiKit.Group(RootName, canvas));
            root.SetAsFirstSibling();
            return root;
        }

        /// <summary>Removes HUD objects that an older scene still has: the HUD builds its parts in code now.</summary>
        public static void RemoveOld(Transform canvas, params string[] names)
        {
            foreach (string name in names)
            {
                Transform old = canvas.Find(name);
                if (old == null) continue;
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
        }

        /// <summary>A label with a soft shadow: readable on any ground without a panel behind it.</summary>
        public static Text Label(string name, Transform parent, int size, Color color, TextAnchor alignment, bool bold = false)
        {
            Text text = UiKit.Label(name, parent, "", size, color, alignment, bold);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -2f);
            return text;
        }

        /// <summary>The empty part of the bars and wave marks.</summary>
        public static readonly Color BarBack = new Color(0.03f, 0.031f, 0.038f, 0.8f);

        /// <summary>A thin bar in a dark frame: the fill grows from the left edge (see SetFill), its lower half is in shade.</summary>
        public static Image Bar(string name, Transform parent, Color color, out Image fill)
        {
            Image back = UiKit.Image(name, parent, null, BarBack);
            UiKit.Stretch(UiKit.Image("Frame", back.transform, null, BarBack), -2f);
            fill = UiKit.Stretch(UiKit.Image("Fill", back.transform, null, color));
            Image shade = UiKit.Stretch(UiKit.Image("Shade", fill.transform, null, new Color(0f, 0f, 0f, 0.28f)));
            shade.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            return back;
        }

        /// <param name="fraction">0..1</param>
        public static void SetFill(Image fill, float fraction) =>
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
    }
}
